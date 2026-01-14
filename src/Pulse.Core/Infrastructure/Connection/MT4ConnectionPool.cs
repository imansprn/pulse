#if WINDOWS
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pulse.MT4Api;
using Pulse.Abstractions.Configuration;
using Microsoft.Extensions.Logging;

namespace Pulse.Core
{
    /// <summary>
    /// Connection pool for MT4 Manager API connections
    /// Provides connection reuse, health monitoring, and automatic failover
    /// </summary>
    public class MT4ConnectionPool : IAsyncDisposable
    {
        private readonly ConcurrentQueue<PooledConnection> _pool = new();
        private readonly SemaphoreSlim _semaphore;
        private readonly ConnectionConfig _config;
        private readonly ILogger<MT4ConnectionPool> _logger;
        private Timer? _healthCheckTimer;
        private string _serverAddr = string.Empty;
        private int _account;
        private string _password = string.Empty;
        private bool _disposed = false;
        
        public MT4ConnectionPool(
            ConnectionConfig config,
            ILogger<MT4ConnectionPool> logger)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _semaphore = new SemaphoreSlim(config.MaxConnections, config.MaxConnections);
        }
        
        public async Task InitializeAsync(string serverAddr, int account, string password)
        {
            _serverAddr = serverAddr;
            _account = account;
            _password = password;
            
            _logger.LogInformation(
                "Initializing connection pool with {Count} connections to {Server}",
                _config.MaxConnections, serverAddr);
            
            // Initialize factory
            var initResult = MT4ManagerAPI.ManagerFactory_Init();
            if (initResult != MT4Constants.ReturnCodes.RET_OK)
            {
                throw new MT4Exception($"Failed to initialize MT4 factory: {initResult}");
            }
            
            var winsockResult = MT4ManagerAPI.ManagerFactory_WinsockStartup(IntPtr.Zero);
            if (winsockResult != MT4Constants.ReturnCodes.RET_OK)
            {
                throw new MT4Exception($"Failed to initialize Winsock: {winsockResult}");
            }
            
            // Create initial connections
            var tasks = new List<Task>();
            for (int i = 0; i < _config.MaxConnections; i++)
            {
                tasks.Add(CreateAndAddConnectionAsync(i));
            }
            
            await Task.WhenAll(tasks);
            
            var createdCount = _pool.Count;
            if (createdCount == 0)
            {
                throw new MT4Exception("Failed to create any connections");
            }
            
            _logger.LogInformation(
                "Connection pool initialized with {Count} connections",
                createdCount);
            
            // Start periodic health checks
            _healthCheckTimer = new Timer(
                HealthCheckCallback,
                null,
                _config.HealthCheckInterval,
                _config.HealthCheckInterval);
        }
        
        private async Task CreateAndAddConnectionAsync(int index)
        {
            try
            {
                var connection = await CreateConnectionAsync();
                if (connection != null)
                {
                    var pooled = new PooledConnection
                    {
                        Handle = connection,
                        CreatedAt = DateTime.UtcNow,
                        LastUsed = DateTime.UtcNow,
                        Index = index
                    };
                    _pool.Enqueue(pooled);
                    _logger.LogInformation("Created connection {Index}", index);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create connection {Index}", index);
            }
        }
        
        private async Task<MT4ManagerHandle?> CreateConnectionAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    var apiVersion = MT4ManagerAPI.MakeApiVersion();
                    var factory = MT4ManagerAPI.ManagerFactory_Create(apiVersion);
                    
                    if (factory == IntPtr.Zero)
                    {
                        throw new MT4Exception("Failed to create manager factory");
                    }
                    
                    var manager = MT4ManagerAPI.ManagerFactory_Create(apiVersion);
                    if (manager == IntPtr.Zero)
                    {
                        throw new MT4Exception("Failed to create manager");
                    }
                    
                    var handle = new MT4ManagerHandle(manager);
                    
                    // Connect
                    var connectResult = MT4ManagerAPI.CManagerInterface_Connect(
                        handle.DangerousGetHandle(),
                        _serverAddr);
                    
                    if (connectResult != MT4Constants.ReturnCodes.RET_OK)
                    {
                        handle.Dispose();
                        throw new MT4ConnectionException(
                            $"Failed to connect: {connectResult}",
                            connectResult);
                    }
                    
                    // Login
                    var loginResult = MT4ManagerAPI.CManagerInterface_Login(
                        handle.DangerousGetHandle(),
                        _account,
                        _password);
                    
                    if (loginResult != MT4Constants.ReturnCodes.RET_OK)
                    {
                        handle.Dispose();
                        throw new MT4AuthenticationException(
                            $"Failed to login: {loginResult}",
                            loginResult);
                    }
                    
                    return handle;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating connection");
                    return null;
                }
            });
        }
        
        public async Task<MT4ManagerHandle> GetConnectionAsync(CancellationToken cancellationToken = default)
        {
            await _semaphore.WaitAsync(cancellationToken);
            
            try
            {
                // Try to get healthy connection from pool
                // Remove Count check - TryDequeue handles empty queue safely
                var attempts = 0;
                var maxAttempts = _config.MaxConnections * 2; // Safety limit
                
                while (attempts < maxAttempts && _pool.TryDequeue(out var pooled))
                {
                    if (IsHealthy(pooled.Handle))
                    {
                        pooled.LastUsed = DateTime.UtcNow;
                        return pooled.Handle;
                    }
                    else
                    {
                        // Connection unhealthy, dispose and try next
                        pooled.Handle.Dispose();
                    }
                    attempts++;
                }
                
                // Pool exhausted or all unhealthy, create new connection
                _logger.LogWarning("Pool exhausted, creating new connection");
                var newConnection = await CreateConnectionAsync();
                if (newConnection == null)
                {
                    throw new MT4Exception("Failed to create new connection");
                }
                return newConnection;
            }
            catch
            {
                _semaphore.Release();
                throw;
            }
        }
        
        public void ReturnConnection(MT4ManagerHandle connection)
        {
            if (connection == null || connection.IsInvalid)
                return;
            
            try
            {
                if (IsHealthy(connection))
                {
                    var pooled = new PooledConnection
                    {
                        Handle = connection,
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
        
        private bool IsHealthy(MT4ManagerHandle connection)
        {
            if (connection == null || connection.IsInvalid)
                return false;
            
            try
            {
                var pingResult = MT4ManagerAPI.CManagerInterface_Ping(
                    connection.DangerousGetHandle());
                return pingResult == MT4Constants.ReturnCodes.RET_OK;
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
            
            // Use proper async handling with cancellation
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
                        if (IsHealthy(pooled.Handle))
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
                            pooled.Handle.Dispose();
                            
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
        
        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;
            
            _disposed = true;
            _healthCheckTimer?.Dispose();
            
            while (_pool.TryDequeue(out var pooled))
            {
                pooled.Handle.Dispose();
            }
            
            _semaphore?.Dispose();
            
            await Task.CompletedTask;
        }
    }
    
    internal class PooledConnection
    {
        public MT4ManagerHandle Handle { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime LastUsed { get; set; }
        public int Index { get; set; }
    }
}
#endif

