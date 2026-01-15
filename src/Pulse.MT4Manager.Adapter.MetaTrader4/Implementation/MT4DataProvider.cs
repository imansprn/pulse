using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Models;
using Pulse.MT4Manager.Wrapper.Contracts;
using Pulse.MT4Manager.Wrapper.Exceptions;
using Pulse.MT4Manager.Adapter.MetaTrader4.Mappers;
using Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Implementation
{
    /// <summary>
    /// MT4 data provider implementation using MetaTrader4.Manager.Wrapper
    /// </summary>
    public class MT4DataProvider : IMT4DataProvider, IDisposable
    {
        private readonly ClrWrapper _wrapper;
        private readonly ILogger<MT4DataProvider> _logger;
        private readonly MT4ConnectionPool? _connectionPool;
        private bool _disposed = false;

        /// <summary>
        /// Initializes a new instance of MT4DataProvider with a connection pool
        /// </summary>
        /// <param name="connectionPool">Connection pool to get ClrWrapper instances from</param>
        /// <param name="logger">Logger</param>
        public MT4DataProvider(
            MT4ConnectionPool connectionPool,
            ILogger<MT4DataProvider> logger)
        {
            if (connectionPool == null)
                throw new ArgumentNullException(nameof(connectionPool));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _connectionPool = connectionPool;
            
            // Get a connection from pool (will be returned when disposed)
            _wrapper = connectionPool.GetConnectionAsync().GetAwaiter().GetResult();
        }
        
        /// <summary>
        /// Initializes a new instance of MT4DataProvider with a specific wrapper
        /// </summary>
        /// <param name="wrapper">ClrWrapper instance</param>
        /// <param name="logger">Logger</param>
        public MT4DataProvider(ClrWrapper wrapper, ILogger<MT4DataProvider> logger)
        {
            _wrapper = wrapper ?? throw new ArgumentNullException(nameof(wrapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _connectionPool = null;
        }
        
        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                // Return connection to pool if it came from pool
                if (_connectionPool != null)
                {
                    _connectionPool.ReturnConnection(_wrapper);
                }
                // Otherwise, wrapper will be disposed by its owner
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing MT4DataProvider");
            }
            finally
            {
                _disposed = true;
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, Quote>> GetQuotesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var symbolInfos = _wrapper.SymbolInfoUpdated();
                    if (symbolInfos == null)
                        return new Dictionary<string, Quote>();

                    var quotes = new Dictionary<string, Quote>();
                    foreach (var symbolInfo in symbolInfos)
                    {
                        if (symbolInfo != null && !string.IsNullOrEmpty(symbolInfo.Symbol))
                        {
                            try
                            {
                                var quote = QuoteMapper.Map(symbolInfo);
                                quotes[quote.Symbol] = quote;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error mapping quote for symbol {Symbol}", symbolInfo.Symbol);
                            }
                        }
                    }
                    return quotes;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting quotes");
                throw new MT4OperationException("Failed to get quotes", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Quote?> GetQuoteAsync(string symbol, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException("Symbol cannot be null or empty", nameof(symbol));

            try
            {
                var quotes = await GetQuotesAsync(cancellationToken);
                quotes.TryGetValue(symbol, out var quote);
                return quote;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting quote for symbol {Symbol}", symbol);
                throw new MT4OperationException($"Failed to get quote for symbol {symbol}", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<int, Trade>> GetTradesAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var tradeRecords = _wrapper.TradesGet();
                    if (tradeRecords == null)
                        return new Dictionary<int, Trade>();

                    var trades = new Dictionary<int, Trade>();
                    foreach (var tradeRecord in tradeRecords)
                    {
                        if (tradeRecord != null && tradeRecord.Order > 0)
                        {
                            try
                            {
                                var trade = TradeMapper.Map(tradeRecord);
                                trades[trade.Order] = trade;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error mapping trade for order {Order}", tradeRecord.Order);
                            }
                        }
                    }
                    return trades;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting trades");
                throw new MT4OperationException("Failed to get trades", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Trade?> GetTradeAsync(int order, CancellationToken cancellationToken = default)
        {
            if (order <= 0)
                throw new ArgumentException("Order must be positive", nameof(order));

            try
            {
                var trades = await GetTradesAsync(cancellationToken);
                trades.TryGetValue(order, out var trade);
                return trade;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting trade for order {Order}", order);
                throw new MT4OperationException($"Failed to get trade for order {order}", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<int, Trade>> GetTradesByLoginAsync(int login, CancellationToken cancellationToken = default)
        {
            if (login <= 0)
                throw new ArgumentException("Login must be positive", nameof(login));

            try
            {
                return await Task.Run(() =>
                {
                    // Use TradesGetByLogin if available, otherwise filter from all trades
                    var tradeRecords = _wrapper.TradesGetByLogin(login, null);
                    if (tradeRecords == null)
                        return new Dictionary<int, Trade>();

                    var trades = new Dictionary<int, Trade>();
                    foreach (var tradeRecord in tradeRecords)
                    {
                        if (tradeRecord != null && tradeRecord.Order > 0)
                        {
                            try
                            {
                                var trade = TradeMapper.Map(tradeRecord);
                                trades[trade.Order] = trade;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error mapping trade for order {Order}", tradeRecord.Order);
                            }
                        }
                    }
                    return trades;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting trades for login {Login}", login);
                throw new MT4OperationException($"Failed to get trades for login {login}", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<int, User>> GetUsersAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var userRecords = _wrapper.UsersGet();
                    if (userRecords == null)
                        return new Dictionary<int, User>();

                    var users = new Dictionary<int, User>();
                    foreach (var userRecord in userRecords)
                    {
                        if (userRecord != null && userRecord.Login > 0)
                        {
                            try
                            {
                                var user = UserMapper.Map(userRecord);
                                users[user.Login] = user;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error mapping user for login {Login}", userRecord.Login);
                            }
                        }
                    }
                    return users;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting users");
                throw new MT4OperationException("Failed to get users", ex);
            }
        }

        /// <inheritdoc />
        public async Task<User?> GetUserAsync(int login, CancellationToken cancellationToken = default)
        {
            if (login <= 0)
                throw new ArgumentException("Login must be positive", nameof(login));

            try
            {
                return await Task.Run(() =>
                {
                    var userRecord = _wrapper.UserRecordGet(login);
                    if (userRecord == null)
                        return null;

                    return UserMapper.Map(userRecord);
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting user for login {Login}", login);
                throw new MT4OperationException($"Failed to get user for login {login}", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, Symbol>> GetSymbolsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var symbols = _wrapper.SymbolsGetAll();
                    if (symbols == null)
                        return new Dictionary<string, Symbol>();

                    var result = new Dictionary<string, Symbol>();
                    foreach (var symbol in symbols)
                    {
                        if (symbol != null && !string.IsNullOrEmpty(symbol.Name))
                        {
                            try
                            {
                                var mappedSymbol = SymbolMapper.Map(symbol);
                                result[mappedSymbol.Name] = mappedSymbol;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error mapping symbol {Name}", symbol.Name);
                            }
                        }
                    }
                    return result;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting symbols");
                throw new MT4OperationException("Failed to get symbols", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Symbol?> GetSymbolAsync(string symbol, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException("Symbol cannot be null or empty", nameof(symbol));

            try
            {
                var symbols = await GetSymbolsAsync(cancellationToken);
                symbols.TryGetValue(symbol, out var result);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting symbol {Symbol}", symbol);
                throw new MT4OperationException($"Failed to get symbol {symbol}", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Dictionary<string, Group>> GetGroupsAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var groups = _wrapper.GroupsGet();
                    if (groups == null)
                        return new Dictionary<string, Group>();

                    var result = new Dictionary<string, Group>();
                    foreach (var group in groups)
                    {
                        if (group != null && !string.IsNullOrEmpty(group.Name))
                        {
                            try
                            {
                                var mappedGroup = GroupMapper.Map(group);
                                result[mappedGroup.Name] = mappedGroup;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Error mapping group {Name}", group.Name);
                            }
                        }
                    }
                    return result;
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting groups");
                throw new MT4OperationException("Failed to get groups", ex);
            }
        }

        /// <inheritdoc />
        public async Task<Group?> GetGroupAsync(string groupName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(groupName))
                throw new ArgumentException("Group name cannot be null or empty", nameof(groupName));

            try
            {
                return await Task.Run(() =>
                {
                    var group = _wrapper.GroupRecordGet(groupName);
                    if (group == null)
                        return null;

                    return GroupMapper.Map(group);
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting group {GroupName}", groupName);
                throw new MT4OperationException($"Failed to get group {groupName}", ex);
            }
        }
    }
}
