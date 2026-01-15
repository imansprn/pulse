using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pulse.Abstractions.Configuration;
using Pulse.MT4Manager.Wrapper.Contracts;
using Pulse.MT4Manager.Wrapper.Configuration;
using Pulse.MT4Manager.Wrapper.Exceptions;
using Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Implementation
{
    /// <summary>
    /// Factory for creating MT4 Manager connections
    /// </summary>
    public class MT4ConnectionFactory : IMT4ConnectionFactory
    {
        private readonly MT4ConnectionPool _connectionPool;
        private readonly ILogger<MT4ConnectionFactory> _logger;
        private readonly string? _dllPath;

        /// <summary>
        /// Initializes a new instance of MT4ConnectionFactory
        /// </summary>
        /// <param name="connectionPool">Connection pool</param>
        /// <param name="logger">Logger</param>
        /// <param name="options">Wrapper options</param>
        public MT4ConnectionFactory(
            MT4ConnectionPool connectionPool,
            ILogger<MT4ConnectionFactory> logger,
            IOptions<MT4WrapperOptions>? options = null)
        {
            _connectionPool = connectionPool ?? throw new ArgumentNullException(nameof(connectionPool));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // Try to find the DLL path
            var optionsValue = options?.Value;
            _dllPath = FindDllPath();
        }

        /// <inheritdoc />
        public async Task<IMT4ManagerConnection> CreateConnectionAsync(
            ConnectionConfig config,
            CancellationToken cancellationToken = default)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            // Get connection from pool
            var wrapper = await _connectionPool.GetConnectionAsync(cancellationToken);
            var connection = new MT4ManagerConnection(wrapper, _logger.CreateLogger<MT4ManagerConnection>());

            return connection;
        }

        /// <inheritdoc />
        public async Task<IMT4ManagerConnection> CreateConnectionAsync(
            string server,
            int account,
            string password,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(server))
                throw new ArgumentException("Server cannot be null or empty", nameof(server));
            if (account <= 0)
                throw new ArgumentException("Account must be positive", nameof(account));
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be null or empty", nameof(password));

            // Create a new ClrWrapper instance
            var connectionParams = new ConnectionParameters
            {
                Server = server,
                Login = account,
                Password = password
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

            var connection = new MT4ManagerConnection(wrapper, _logger.CreateLogger<MT4ManagerConnection>());
            
            // Note: ClrWrapper constructor already connects and logs in
            // But we verify the connection
            if (!connection.IsConnected)
            {
                await connection.ConnectAsync(server, cancellationToken);
                await connection.LoginAsync(account, password, cancellationToken);
            }

            return connection;
        }

        private string? FindDllPath()
        {
            // Try common locations for mtmanapi64.dll
            var possiblePaths = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mtmanapi64.dll"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mtmanapi.dll"),
                Path.Combine(Directory.GetCurrentDirectory(), "mtmanapi64.dll"),
                Path.Combine(Directory.GetCurrentDirectory(), "mtmanapi.dll"),
                Path.Combine(Environment.CurrentDirectory, "mtmanapi64.dll"),
                Path.Combine(Environment.CurrentDirectory, "mtmanapi.dll"),
                // Try relative to the project
                Path.Combine("..", "..", "MetaTrader4.Manager.Wrapper", "Libraries", "mtmanapi", "mtmanapi64.dll"),
                Path.Combine("..", "..", "MetaTrader4.Manager.Wrapper", "Libraries", "mtmanapi", "mtmanapi.dll")
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    _logger.LogInformation("Found MT4 DLL at: {Path}", path);
                    return Path.GetFullPath(path);
                }
            }

            _logger.LogWarning("MT4 DLL not found in common locations. Will use default path.");
            return null;
        }
    }
}
