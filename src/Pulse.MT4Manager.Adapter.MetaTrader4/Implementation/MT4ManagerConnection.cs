using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.MT4Manager.Wrapper.Contracts;
using Pulse.MT4Manager.Wrapper.Exceptions;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Implementation
{
    /// <summary>
    /// MT4 Manager connection implementation using MetaTrader4.Manager.Wrapper
    /// </summary>
    public class MT4ManagerConnection : IMT4ManagerConnection
    {
        private readonly ClrWrapper _wrapper;
        private readonly ILogger<MT4ManagerConnection> _logger;
        private bool _disposed = false;

        /// <summary>
        /// Initializes a new instance of MT4ManagerConnection
        /// </summary>
        /// <param name="wrapper">ClrWrapper instance</param>
        /// <param name="logger">Logger</param>
        public MT4ManagerConnection(ClrWrapper wrapper, ILogger<MT4ManagerConnection> logger)
        {
            _wrapper = wrapper ?? throw new ArgumentNullException(nameof(wrapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <inheritdoc />
        public bool IsConnected => _wrapper.IsConnected();

        /// <inheritdoc />
        public async Task ConnectAsync(string server, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(server))
                throw new ArgumentException("Server address cannot be null or empty", nameof(server));

            try
            {
                await Task.Run(() =>
                {
                    var result = _wrapper.Connect(server);
                    if (result != 0)
                    {
                        throw new MT4ConnectionException(
                            $"Failed to connect to {server}. Error code: {result}",
                            result);
                    }
                }, cancellationToken);

                _logger.LogInformation("Connected to MT4 server: {Server}", server);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (!(ex is MT4ConnectionException))
            {
                throw new MT4ConnectionException($"Error connecting to {server}", ex);
            }
        }

        /// <inheritdoc />
        public async Task LoginAsync(int account, string password, CancellationToken cancellationToken = default)
        {
            if (account <= 0)
                throw new ArgumentException("Account must be positive", nameof(account));
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be null or empty", nameof(password));

            try
            {
                await Task.Run(() =>
                {
                    var result = _wrapper.Login(account, password);
                    if (result != 0)
                    {
                        throw new MT4AuthenticationException(
                            $"Failed to login with account {account}. Error code: {result}",
                            result);
                    }
                }, cancellationToken);

                _logger.LogInformation("Logged in to MT4 server with account: {Account}", account);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (!(ex is MT4AuthenticationException))
            {
                throw new MT4AuthenticationException($"Error logging in with account {account}", ex);
            }
        }

        /// <inheritdoc />
        public async Task DisconnectAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await Task.Run(() =>
                {
                    _wrapper.Disconnect();
                }, cancellationToken);

                _logger.LogInformation("Disconnected from MT4 server");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disconnecting from MT4 server");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<bool> PingAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var result = _wrapper.Ping();
                    return result == 0;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ping failed");
                return false;
            }
        }

        /// <summary>
        /// Gets the underlying ClrWrapper instance (for internal use)
        /// </summary>
        internal ClrWrapper Wrapper => _wrapper;

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                if (IsConnected)
                {
                    _wrapper.Disconnect();
                }
                _wrapper.Dispose();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing MT4ManagerConnection");
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
