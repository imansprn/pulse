using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Pulse.Abstractions.Models;

namespace Pulse.MT4Manager.Wrapper.Contracts
{
    /// <summary>
    /// Interface for accessing MT4 data (quotes, trades, users, symbols, groups)
    /// </summary>
    public interface IMT4DataProvider
    {
        /// <summary>
        /// Get all updated quotes
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Dictionary of symbol to quote</returns>
        Task<Dictionary<string, Quote>> GetQuotesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a specific quote by symbol
        /// </summary>
        /// <param name="symbol">Symbol name</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Quote or null if not found</returns>
        Task<Quote?> GetQuoteAsync(string symbol, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get all trades
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Dictionary of order ID to trade</returns>
        Task<Dictionary<int, Trade>> GetTradesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a specific trade by order ID
        /// </summary>
        /// <param name="order">Order ID</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Trade or null if not found</returns>
        Task<Trade?> GetTradeAsync(int order, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get all trades for a specific login/account
        /// </summary>
        /// <param name="login">Account login</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Dictionary of order ID to trade</returns>
        Task<Dictionary<int, Trade>> GetTradesByLoginAsync(int login, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get all users
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Dictionary of login to user</returns>
        Task<Dictionary<int, User>> GetUsersAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a specific user by login
        /// </summary>
        /// <param name="login">Account login</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>User or null if not found</returns>
        Task<User?> GetUserAsync(int login, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get all symbols
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Dictionary of symbol name to symbol</returns>
        Task<Dictionary<string, Symbol>> GetSymbolsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a specific symbol by name
        /// </summary>
        /// <param name="symbol">Symbol name</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Symbol or null if not found</returns>
        Task<Symbol?> GetSymbolAsync(string symbol, CancellationToken cancellationToken = default);

        /// <summary>
        /// Get all groups
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Dictionary of group name to group</returns>
        Task<Dictionary<string, Group>> GetGroupsAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a specific group by name
        /// </summary>
        /// <param name="groupName">Group name</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Group or null if not found</returns>
        Task<Group?> GetGroupAsync(string groupName, CancellationToken cancellationToken = default);
    }
}
