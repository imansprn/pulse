using System;
using System.Threading;
using System.Threading.Tasks;

namespace Pulse.MT4Manager.Wrapper.Contracts
{
    /// <summary>
    /// Interface for MT4 Manager connection management
    /// </summary>
    public interface IMT4ManagerConnection : IDisposable
    {
        /// <summary>
        /// Gets whether the connection is currently connected
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// Connect to the MT4 server
        /// </summary>
        /// <param name="server">Server address (host:port)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        Task ConnectAsync(string server, CancellationToken cancellationToken = default);

        /// <summary>
        /// Login to the MT4 server
        /// </summary>
        /// <param name="account">Account number</param>
        /// <param name="password">Password</param>
        /// <param name="cancellationToken">Cancellation token</param>
        Task LoginAsync(int account, string password, CancellationToken cancellationToken = default);

        /// <summary>
        /// Disconnect from the MT4 server
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        Task DisconnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Ping the server to check connection health
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>True if ping successful, false otherwise</returns>
        Task<bool> PingAsync(CancellationToken cancellationToken = default);
    }
}
