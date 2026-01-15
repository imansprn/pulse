using System.Threading;
using System.Threading.Tasks;
using Pulse.Abstractions.Configuration;

namespace Pulse.MT4Manager.Wrapper.Contracts
{
    /// <summary>
    /// Factory interface for creating MT4 Manager connections
    /// </summary>
    public interface IMT4ConnectionFactory
    {
        /// <summary>
        /// Create a new MT4 Manager connection
        /// </summary>
        /// <param name="config">Connection configuration</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>New connection instance</returns>
        Task<IMT4ManagerConnection> CreateConnectionAsync(
            ConnectionConfig config,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Create a new MT4 Manager connection with explicit connection parameters
        /// </summary>
        /// <param name="server">Server address (host:port)</param>
        /// <param name="account">Account number</param>
        /// <param name="password">Password</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>New connection instance</returns>
        Task<IMT4ManagerConnection> CreateConnectionAsync(
            string server,
            int account,
            string password,
            CancellationToken cancellationToken = default);
    }
}
