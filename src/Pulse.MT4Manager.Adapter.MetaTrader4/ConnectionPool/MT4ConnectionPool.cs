using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pulse.MT4Manager.Wrapper.Configuration;
using Pulse.MT4Manager.Wrapper.Exceptions;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool
{
    /// <summary>
    /// Connection pool for managing ClrWrapper instances
    /// </summary>
    public class MT4ConnectionPool : IDisposable
    {
        private readonly ConcurrentQueue<PooledConnection> _pool = new();
        private readonly SemaphoreSlim _semaphore;
        private readonly ILogger<MT4ConnectionPool> _logger;
        private readonly MT4WrapperOptions _options;
        private readonly string? _dllPath;
        private string _server = string.Empty;
        private int _account;
        private string _password = string.Empty;
        private bool _disposed = false;
        private Timer? _healthCheckTimer;

        /// <summary>
        /// Initializes a new instance of MT4ConnectionPool
        /// </summary>
        /// <param name="logger">Logger</param>
        /// <param name="options">Wrapper options</param>
        public MT4ConnectionPool(
            ILogger<MT4ConnectionPool> logger,
            IOptions<MT4WrapperOptions>? options = null)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _options = options?.Value ?? new MT4WrapperOptions();
            _semaphore = new SemaphoreSlim(_options.ConnectionPoolSize, _options.ConnectionPoolSize);
            _dllPath = FindDllPath();
        }

        /// <summary>
        /// Initialize the connection pool with connection parameters
        /// </summary>
        public async Task InitializeAsync(string server, int account, string password)
        {
            if (string.IsNullOrWhiteSpace(server))
                throw new ArgumentException("Server cannot be null or empty", nameof(server));
            if (account <= 0)
                throw new ArgumentException("Account must be positive", nameof(account));
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be null or empty", nameof(password));

            _server = server;
            _account = account;
            _password = password;

            _logger.LogInformation(
                "Initializing connection pool with {Count} connections to {Server}",
                _options.ConnectionPoolSize, server);

            // Create initial connections
            var tasks = new List<Task>();
            for (int i = 0; i < _options.ConnectionPoolSize; i++)
            {
                tasks.Add(CreateAndAddConnectionAsync(i));
            }

            await Task.WhenAll(tasks);

            var createdCount = _pool.Count;
            if (createdCount == 0)
            {
                throw new MT4ConnectionException("Failed to create any connections");
            }

            _logger.LogInformation(
                "Connection pool initialized with {Count} connections",
                createdCount);

            // Start periodic health checks
            _healthCheckTimer = new Timer(
                HealthCheckCallback,
                null,
                _options.HealthCheckInterval,
                _options.HealthCheckInterval);
        }

        /// <summary>
        /// Get a connection from the pool
        /// </summary>
        public async Task<ClrWrapper> GetConnectionAsync(CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);

            try
            {
                // Try to get healthy connection from pool
                var attempts = 0;
                var maxAttempts = _options.ConnectionPoolSize * 2;

                while (attempts < maxAttempts && _pool.TryDequeue(out var pooled))
                {
                    if (IsHealthy(pooled.Wrapper))
                    {
                        pooled.LastUsed = DateTime.UtcNow;
                        return pooled.Wrapper;
                    }
                    else
                    {
                        // Connection unhealthy, dispose and try next
                        try
                        {
                            pooled.Wrapper.Dispose();
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error disposing unhealthy connection");
                        }
                    }
                    attempts++;
                }

                // Pool exhausted or all unhealthy, create new connection
                _logger.LogWarning("Pool exhausted, creating new connection");
                return await CreateConnectionAsync();
            }
            catch
            {
                _semaphore.Release();
                throw;
            }
        }

        /// <summary>
        /// Return a connection to the pool
        /// </summary>
        public void ReturnConnection(ClrWrapper connection)
        {
            if (connection == null || _disposed)
            {
                try
                {
                    connection?.Dispose();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error disposing connection");
                }
                return;
            }

            try
            {
                if (IsHealthy(connection))
                {
                    var pooled = new PooledConnection
                    {
                        Wrapper = connection,
                        LastUsed = DateTime.UtcNow
                    };
                    _pool.Enqueue(pooled);
                }
                else
                {
                    _logger.LogWarning("Connection unhealthy, disposing");
                    connection.Dispose();
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private async Task CreateAndAddConnectionAsync(int index)
        {
            try
            {
                var connection = await CreateConnectionAsync();
                var pooled = new PooledConnection
                {
                    Wrapper = connection,
                    CreatedAt = DateTime.UtcNow,
                    LastUsed = DateTime.UtcNow,
                    Index = index
                };
                _pool.Enqueue(pooled);
                _logger.LogInformation("Created connection {Index}", index);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create connection {Index}", index);
            }
        }

        private async Task<ClrWrapper> CreateConnectionAsync()
        {
            return await Task.Run(() =>
            {
                var connectionParams = new ConnectionParameters
                {
                    Server = _server,
                    Login = _account,
                    Password = _password
                };

                ClrWrapper wrapper;
                if (!string.IsNullOrEmpty(_dllPath))
                {
                    wrapper = new ClrWrapper(connectionParams, _dllPath);
                }
                else
                {
                    wrapper = new ClrWrapper(connectionParams);
                }

                // Verify connection
                if (!wrapper.IsConnected())
                {
                    throw new MT4ConnectionException("Failed to create connected wrapper");
                }

                return wrapper;
            });
        }

        private bool IsHealthy(ClrWrapper connection)
        {
            if (connection == null)
                return false;

            try
            {
                return connection.IsConnected() && connection.Ping() == 0;
            }
            catch
            {
                return false;
            }
        }

        private void HealthCheckCallback(object? state)
        {
            if (_disposed)
                return;

            _ = Task.Run(async () =>
            {
                try
                {
                    var healthyCount = 0;
                    var unhealthyCount = 0;

                    var connections = new List<PooledConnection>();
                    while (_pool.TryDequeue(out var pooled))
                    {
                        connections.Add(pooled);
                    }

                    foreach (var pooled in connections)
                    {
                        if (IsHealthy(pooled.Wrapper))
                        {
                            healthyCount++;
                            _pool.Enqueue(pooled);
                        }
                        else
                        {
                            unhealthyCount++;
                            _logger.LogWarning(
                                "Connection {Index} unhealthy, disposing",
                                pooled.Index);
                            try
                            {
                                pooled.Wrapper.Dispose();
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error disposing unhealthy connection");
                            }

                            // Try to recreate
                            await CreateAndAddConnectionAsync(pooled.Index);
                        }
                    }

                    if (unhealthyCount > 0)
                    {
                        _logger.LogInformation(
                            "Health check: {Healthy} healthy, {Unhealthy} unhealthy",
                            healthyCount, unhealthyCount);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in health check callback");
                }
            });
        }

        private string? FindDllPath()
        {
            // Try common locations for mtmanapi64.dll
            var possiblePaths = new[]
            {
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mtmanapi64.dll"),
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mtmanapi.dll"),
                System.IO.Path.Combine(Directory.GetCurrentDirectory(), "mtmanapi64.dll"),
                System.IO.Path.Combine(Directory.GetCurrentDirectory(), "mtmanapi.dll"),
                System.IO.Path.Combine(Environment.CurrentDirectory, "mtmanapi64.dll"),
                System.IO.Path.Combine(Environment.CurrentDirectory, "mtmanapi.dll"),
                // Try relative to the project
                System.IO.Path.Combine("..", "..", "MetaTrader4.Manager.Wrapper", "Libraries", "mtmanapi", "mtmanapi64.dll"),
                System.IO.Path.Combine("..", "..", "MetaTrader4.Manager.Wrapper", "Libraries", "mtmanapi", "mtmanapi.dll")
            };

            foreach (var path in possiblePaths)
            {
                if (System.IO.File.Exists(path))
                {
                    _logger.LogInformation("Found MT4 DLL at: {Path}", path);
                    return System.IO.Path.GetFullPath(path);
                }
            }

            _logger.LogWarning("MT4 DLL not found in common locations. Will use default path.");
            return null;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;
            _healthCheckTimer?.Dispose();

            while (_pool.TryDequeue(out var pooled))
            {
                try
                {
                    pooled.Wrapper.Dispose();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Error disposing connection");
                }
            }

            _semaphore?.Dispose();
        }

        private class PooledConnection
        {
            public ClrWrapper Wrapper { get; set; } = null!;
            public DateTime CreatedAt { get; set; }
            public DateTime LastUsed { get; set; }
            public int Index { get; set; }
        }
    }
}
