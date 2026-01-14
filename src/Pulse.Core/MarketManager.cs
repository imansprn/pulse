#if WINDOWS
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Pulse.MT4Api;
using Pulse.Abstractions.Configuration;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Models;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Pulse.Core
{
    /// <summary>
    /// Manages MT4 market data connections with connection pooling,
    /// health monitoring, and real-time data pumping
    /// </summary>
    public class MarketManager : IPumpReceiver, IHostedService, IDisposable
    {
        private string _serverAddr = string.Empty;
        private int _account;
        private string _password = string.Empty;
        private readonly ILogger<MarketManager> _logger;
        private readonly ConnectionConfig _config;
        private readonly IHealthCheckRegistry _healthRegistry;
        
        // Connection management
        private readonly MT4ConnectionPool _connectionPool;
        private MT4ManagerHandle? _primaryConnection;
        /// <summary>
        /// CRITICAL: Pump callback delegate must be stored as instance field
        /// to prevent garbage collection. If GC collects this delegate,
        /// MT4 callbacks will fail and the system will crash.
        /// </summary>
        private readonly MT4ManagerAPI.PumpCallback _pumpCallback;
        private readonly SemaphoreSlim _connectionLock = new(1, 1);
        
        // Data caches (thread-safe)
        private readonly ConcurrentDictionary<int, User> _users = new();
        private readonly ConcurrentDictionary<int, Trade> _trades = new();
        private readonly ConcurrentDictionary<string, Quote> _quotes = new();
        private readonly ConcurrentDictionary<string, Symbol> _symbols = new();
        private readonly ConcurrentDictionary<string, Group> _groups = new();
        
        // Circuit breaker
        private readonly CircuitBreaker _circuitBreaker;
        
        // Rate limiter
        private readonly RateLimiter _rateLimiter;
        
        // Background tasks and cancellation
        private Task? _healthMonitorTask;
        private readonly CancellationTokenSource _shutdownCts = new();
        private readonly SemaphoreSlim _pumpSemaphore = new(Environment.ProcessorCount * 2, Environment.ProcessorCount * 2);
        
        // Events for subscribers
        public event Action<Quote>? OnQuoteUpdated;
        public event Action<Trade, TradeChangeType>? OnTradeChanged;
        public event Action<User>? OnUserUpdated;
        public event Action<Symbol>? OnSymbolUpdated;
        public event Action<Group>? OnGroupUpdated;
        
        // Health status
        private PumpHealthStatus _healthStatus = new();
        private readonly object _healthLock = new();
        
        public MarketManager(
            ILogger<MarketManager> logger,
            ConnectionConfig config,
            IHealthCheckRegistry healthRegistry)
        {
            _logger = logger;
            _config = config;
            _healthRegistry = healthRegistry;
            
            // Connection info will be set in StartAsync
            
            // CRITICAL: Initialize callback delegate in constructor to prevent GC
            // This delegate must remain alive for the lifetime of the object
            _pumpCallback = PumpReceiverBridge.GetCallback() as MT4ManagerAPI.PumpCallback 
                ?? throw new InvalidOperationException("Failed to get pump callback");
            
            _connectionPool = new MT4ConnectionPool(config, logger);
            _circuitBreaker = new CircuitBreaker(
                config.CircuitBreakerThreshold,
                config.CircuitBreakerTimeout,
                logger);
            _rateLimiter = new RateLimiter(
                config.MaxRequestsPerMinute,
                config.RateLimitWindow,
                logger);
        }
        
        public async Task StartAsync(string serverAddr, int account, string password, CancellationToken cancellationToken)
        {
            SetConnectionInfo(serverAddr, account, password);
            _logger.LogInformation("Starting MarketManager for {Server}", serverAddr);
            
            // Initialize connection pool
            await _connectionPool.InitializeAsync(serverAddr, account, password);
            
            // Register health check
            _healthRegistry.Register("mt4_market", CheckHealth);
            
            // Start pumping
            await ConnectAndStartPumpingAsync(cancellationToken);
            
            // Start background health monitor with proper cancellation
            _healthMonitorTask = Task.Run(async () =>
            {
                try
                {
                    await HealthMonitorLoopAsync(_shutdownCts.Token);
                }
                catch (OperationCanceledException)
                {
                    // Expected during shutdown
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Health monitor loop failed");
                }
            }, _shutdownCts.Token);
            
            _logger.LogInformation("MarketManager started successfully");
        }
        
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(_serverAddr))
            {
                throw new InvalidOperationException("Server address not set. Use StartAsync(serverAddr, account, password, cancellationToken)");
            }
            await StartAsync(_serverAddr, _account, _password, cancellationToken);
        }
        
        private Task<bool> CheckHealth()
        {
            return Task.FromResult(_healthStatus.IsHealthy());
        }
        
        private async Task ConnectAndStartPumpingAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await _connectionLock.WaitAsync(cancellationToken);
                    
                    if (_primaryConnection != null && IsConnectionHealthy(_primaryConnection))
                    {
                        _connectionLock.Release();
                        return;
                    }
                    
                    // Get connection from pool
                    _primaryConnection = await _connectionPool.GetConnectionAsync(cancellationToken);
                    
                    // Register this instance as the global receiver
                    // Note: _pumpCallback is already initialized in constructor to prevent GC
                    PumpReceiverBridge.SetGlobalReceiver(this);
                    
                    // Start pumping using the stored callback delegate
                    // CRITICAL: Must use instance field _pumpCallback, not a local variable
                    int flags = MT4Constants.ClientFlags.CLIENT_FLAGS_HIDENEWS | MT4Constants.ClientFlags.CLIENT_FLAGS_HIDEMAIL;
                    int result = MT4ManagerAPI.CManagerInterface_PumpingSwitchEx(
                        _primaryConnection.DangerousGetHandle(),
                        _pumpCallback, // Use instance field to prevent GC
                        flags,
                        IntPtr.Zero);
                    
                    if (result != MT4Constants.ReturnCodes.RET_OK)
                    {
                        throw new MT4Exception($"Failed to start pumping: {result}");
                    }
                    
                    UpdateHealthStatus(isActive: true, error: null);
                    _logger.LogInformation("Pumping started successfully");
                    
                    _connectionLock.Release();
                    return;
                }
                catch (Exception ex)
                {
                    _connectionLock.Release();
                    _logger.LogError(ex, "Failed to connect and start pumping");
                    UpdateHealthStatus(isActive: false, error: ex.Message);
                    await Task.Delay(3000, cancellationToken);
                }
            }
        }
        
        private void SetConnectionInfo(string serverAddr, int account, string password)
        {
            if (string.IsNullOrWhiteSpace(serverAddr))
                throw new ArgumentException("Server address cannot be null or empty", nameof(serverAddr));
            if (account <= 0)
                throw new ArgumentException("Account must be positive", nameof(account));
            if (string.IsNullOrWhiteSpace(password))
                throw new ArgumentException("Password cannot be null or empty", nameof(password));
            
            _serverAddr = serverAddr;
            _account = account;
            _password = password;
        }
        
        // IPumpReceiver implementation
        public void OnPump(int code, int typ, IntPtr data, IntPtr param)
        {
            // Critical: Process asynchronously to avoid blocking MT4 callback thread
            // Use bounded concurrency to prevent task explosion
            if (_pumpSemaphore.CurrentCount > 0 && !_shutdownCts.Token.IsCancellationRequested)
            {
                _ = Task.Run(async () =>
                {
                    await _pumpSemaphore.WaitAsync(_shutdownCts.Token);
                    try
                    {
                        await ProcessPumpEventAsync(code, typ, data);
                    }
                    catch (OperationCanceledException)
                    {
                        // Expected during shutdown
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing pump event {Code} in background task", code);
                    }
                    finally
                    {
                        _pumpSemaphore.Release();
                    }
                }, _shutdownCts.Token);
            }
            else
            {
                _logger.LogWarning("Pump event queue saturated or shutting down, dropping event {Code}", code);
            }
        }
        
        private async Task ProcessPumpEventAsync(int code, int typ, IntPtr data)
        {
            try
            {
                UpdateHealthStatus(isActive: true, error: null);
                
                switch (code)
                {
                    case MT4Constants.PumpEvents.PUMP_START_PUMPING:
                        await HandleStartPumpingAsync();
                        break;
                    case MT4Constants.PumpEvents.PUMP_STOP_PUMPING:
                        await HandleStopPumpingAsync();
                        break;
                    case MT4Constants.PumpEvents.PUMP_UPDATE_BIDASK:
                        await HandleUpdateBidAskAsync();
                        break;
                    case MT4Constants.PumpEvents.PUMP_UPDATE_TRADES:
                        await HandleUpdateTradesAsync(typ, data);
                        break;
                    case MT4Constants.PumpEvents.PUMP_UPDATE_USERS:
                        await HandleUpdateUsersAsync(data);
                        break;
                    case MT4Constants.PumpEvents.PUMP_UPDATE_GROUPS:
                        await HandleUpdateGroupsAsync();
                        break;
                    case MT4Constants.PumpEvents.PUMP_UPDATE_SYMBOLS:
                        await HandleUpdateSymbolsAsync(data);
                        break;
                    case MT4Constants.PumpEvents.PUMP_UPDATE_ONLINE:
                        await HandleUpdateOnlineAsync(data);
                        break;
                    default:
                        _logger.LogDebug("Unhandled pump event: {Code}", code);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing pump event {Code}", code);
                UpdateHealthStatus(isActive: true, error: ex.Message);
            }
        }
        
        private async Task HandleStartPumpingAsync()
        {
            _logger.LogInformation("Pump started - initializing data");
            
            try
            {
                // Refresh all data on pump start
                await Task.WhenAll(
                    RefreshGroupsAsync(),
                    RefreshSymbolsAsync(),
                    RefreshTradesAsync(),
                    RefreshUsersAsync()
                );
                
                UpdateHealthStatus(isActive: true, error: null);
                _logger.LogInformation("Pump initialization completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during pump start initialization");
                UpdateHealthStatus(isActive: true, error: ex.Message);
            }
        }
        
        private async Task HandleStopPumpingAsync()
        {
            _logger.LogWarning("Pump stopped");
            UpdateHealthStatus(isActive: false, error: null);
            
            // Clear caches
            _users.Clear();
            _trades.Clear();
            _quotes.Clear();
            _symbols.Clear();
            _groups.Clear();
        }
        
        private async Task RefreshGroupsAsync()
        {
            using var cts = new CancellationTokenSource(_config.ConnectionTimeout);
            try
            {
                var connection = await _connectionPool.GetConnectionAsync(cts.Token);
                try
                {
                    var groupsPtr = MT4ManagerAPI.CManagerInterface_GroupsGet(
                        connection.DangerousGetHandle());
                    
                    if (groupsPtr != IntPtr.Zero)
                    {
                        var groups = MT4Marshal.MarshalGroupVector(groupsPtr);
                        foreach (var group in groups)
                        {
                            _groups[group.Name] = group;
                        }
                        _logger.LogDebug("Refreshed {Count} groups", groups.Length);
                    }
                }
                finally
                {
                    _connectionPool.ReturnConnection(connection);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("RefreshGroupsAsync timeout");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing groups");
                throw;
            }
        }
        
        private async Task RefreshSymbolsAsync()
        {
            using var cts = new CancellationTokenSource(_config.ConnectionTimeout);
            try
            {
                var connection = await _connectionPool.GetConnectionAsync(cts.Token);
                try
                {
                    var symbolsPtr = MT4ManagerAPI.CManagerInterface_SymbolsGetAll(
                        connection.DangerousGetHandle());
                    
                    if (symbolsPtr != IntPtr.Zero)
                    {
                        var symbols = MT4Marshal.MarshalSymbolVector(symbolsPtr);
                        foreach (var symbol in symbols)
                        {
                            _symbols[symbol.Name] = symbol;
                        }
                        _logger.LogDebug("Refreshed {Count} symbols", symbols.Length);
                    }
                }
                finally
                {
                    _connectionPool.ReturnConnection(connection);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("RefreshSymbolsAsync timeout");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing symbols");
                throw;
            }
        }
        
        private async Task RefreshTradesAsync()
        {
            using var cts = new CancellationTokenSource(_config.ConnectionTimeout);
            try
            {
                var connection = await _connectionPool.GetConnectionAsync(cts.Token);
                try
                {
                    var tradesPtr = MT4ManagerAPI.CManagerInterface_TradesGet(
                        connection.DangerousGetHandle());
                    
                    if (tradesPtr != IntPtr.Zero)
                    {
                        var trades = MT4Marshal.MarshalTradeVector(tradesPtr);
                        foreach (var trade in trades)
                        {
                            _trades[trade.Order] = trade;
                        }
                        _logger.LogDebug("Refreshed {Count} trades", trades.Length);
                    }
                }
                finally
                {
                    _connectionPool.ReturnConnection(connection);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("RefreshTradesAsync timeout");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing trades");
                throw;
            }
        }
        
        private async Task RefreshUsersAsync()
        {
            using var cts = new CancellationTokenSource(_config.ConnectionTimeout);
            try
            {
                var connection = await _connectionPool.GetConnectionAsync(cts.Token);
                try
                {
                    var usersPtr = MT4ManagerAPI.CManagerInterface_UsersGet(
                        connection.DangerousGetHandle());
                    
                    if (usersPtr != IntPtr.Zero)
                    {
                        var users = MT4Marshal.MarshalUserVector(usersPtr);
                        foreach (var user in users)
                        {
                            _users[user.Login] = user;
                        }
                        _logger.LogDebug("Refreshed {Count} users", users.Length);
                    }
                }
                finally
                {
                    _connectionPool.ReturnConnection(connection);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("RefreshUsersAsync timeout");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing users");
                throw;
            }
        }
        
        private async Task HandleUpdateUsersAsync(IntPtr data)
        {
            if (data == IntPtr.Zero)
            {
                _logger.LogWarning("Received null user data pointer");
                return;
            }
            
            // CRITICAL: Marshal immediately - IntPtr may become invalid
            User user;
            try
            {
                user = MT4Marshal.MarshalUserRecord(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marshaling user record");
                return;
            }
            
            try
            {
                if (user.Login <= 0)
                {
                    _logger.LogWarning("Invalid user login: {Login}", user.Login);
                    return;
                }
                
                _users[user.Login] = user;
                OnUserUpdated?.Invoke(user);
                
                _logger.LogDebug("User updated: {Login}", user.Login);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling user update");
                // Don't rethrow - continue processing other events
            }
        }
        
        private async Task HandleUpdateGroupsAsync()
        {
            try
            {
                await RefreshGroupsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling group update");
                throw;
            }
        }
        
        private async Task HandleUpdateSymbolsAsync(IntPtr data)
        {
            if (data == IntPtr.Zero)
            {
                _logger.LogWarning("Received null symbol data pointer");
                return;
            }
            
            // CRITICAL: Marshal immediately - IntPtr may become invalid
            Symbol symbol;
            try
            {
                symbol = MT4Marshal.MarshalConSymbol(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marshaling symbol record");
                return;
            }
            
            try
            {
                if (string.IsNullOrWhiteSpace(symbol.Name))
                {
                    _logger.LogWarning("Invalid symbol name");
                    return;
                }
                
                _symbols[symbol.Name] = symbol;
                OnSymbolUpdated?.Invoke(symbol);
                
                _logger.LogDebug("Symbol updated: {Name}", symbol.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling symbol update");
                // Don't rethrow - continue processing other events
            }
        }
        
        private async Task HandleUpdateOnlineAsync(IntPtr data)
        {
            if (data == IntPtr.Zero)
            {
                _logger.LogWarning("Received null online user data pointer");
                return;
            }
            
            // CRITICAL: Marshal immediately - IntPtr may become invalid
            OnlineUser onlineUser;
            try
            {
                onlineUser = MT4Marshal.MarshalOnlineRecord(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marshaling online user record");
                return;
            }
            
            try
            {
                if (onlineUser.Login <= 0)
                {
                    _logger.LogWarning("Invalid online user login: {Login}", onlineUser.Login);
                    return;
                }
                
                // Process online user update
                _logger.LogDebug("Online user update: Login={Login}, IP={IP}", onlineUser.Login, onlineUser.Ip);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling online update");
                // Don't rethrow - continue processing other events
            }
        }
        
        private const int MAX_SYMBOLS_PER_UPDATE = 100;
        
        private async Task<List<Quote>> GetSymbolInfoUpdatedAsync(int maxSymbols = MAX_SYMBOLS_PER_UPDATE)
        {
            using var cts = new CancellationTokenSource(_config.ConnectionTimeout);
            var connection = await _connectionPool.GetConnectionAsync(cts.Token);
            try
            {
                var symbolsPtr = MT4ManagerAPI.CManagerInterface_SymbolInfoUpdated(
                    connection.DangerousGetHandle(),
                    maxSymbols);
                
                if (symbolsPtr == IntPtr.Zero)
                    return new List<Quote>();
                
                // Marshal SymbolInfoVector using vector marshaling helper
                var quotes = MT4Marshal.MarshalSymbolInfoVector(symbolsPtr);
                return quotes.ToList();
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("GetSymbolInfoUpdatedAsync timeout");
                return new List<Quote>();
            }
            finally
            {
                _connectionPool.ReturnConnection(connection);
            }
        }
        
        private async Task ReconnectAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Reconnecting to MT4");
            
            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                if (_primaryConnection != null)
                {
                    // SafeHandle.Dispose() already calls ReleaseHandle() which calls Release
                    // Do NOT call Release explicitly - it causes double release
                    _primaryConnection.Dispose();
                    _primaryConnection = null;
                }
                
                await ConnectAndStartPumpingAsync(cancellationToken);
            }
            finally
            {
                _connectionLock.Release();
            }
        }
        
        private async Task HandleUpdateBidAskAsync()
        {
            if (!_rateLimiter.Allow())
            {
                _logger.LogWarning("Rate limit exceeded for BIDASK updates");
                return;
            }
            
            try
            {
                var quotes = await GetSymbolInfoUpdatedAsync(MAX_SYMBOLS_PER_UPDATE);
                
                if (quotes == null || quotes.Count == 0)
                {
                    _logger.LogDebug("No quotes to update in BIDASK event");
                    return;
                }
                
                foreach (var quote in quotes)
                {
                    if (quote == null || string.IsNullOrWhiteSpace(quote.Symbol))
                    {
                        _logger.LogWarning("Invalid quote in BIDASK update");
                        continue;
                    }
                    
                    _quotes[quote.Symbol] = quote;
                    OnQuoteUpdated?.Invoke(quote);
                }
                
                UpdateHealthStatus(lastBidAskTime: DateTime.UtcNow);
                _logger.LogDebug("Processed {Count} quote updates", quotes.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling BIDASK update");
                // Don't rethrow - continue processing other events
            }
        }
        
        private async Task HandleUpdateTradesAsync(int typ, IntPtr data)
        {
            if (data == IntPtr.Zero)
            {
                _logger.LogWarning("Received null trade data pointer");
                return;
            }
            
            // CRITICAL: Marshal immediately - IntPtr may become invalid
            Trade trade;
            try
            {
                trade = MT4Marshal.MarshalTradeRecord(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marshaling trade record");
                return;
            }
            
            try
            {
                if (trade.Order <= 0)
                {
                    _logger.LogWarning("Invalid trade order: {Order}", trade.Order);
                    return;
                }
                
                var changeType = (TradeChangeType)typ;
                
                switch (changeType)
                {
                    case Pulse.Abstractions.Models.TradeChangeType.Add:
                        _trades[trade.Order] = trade;
                        OnTradeChanged?.Invoke(trade, changeType);
                        _logger.LogDebug("Trade added: Order={Order}, Symbol={Symbol}", trade.Order, trade.Symbol);
                        break;
                    case Pulse.Abstractions.Models.TradeChangeType.Update:
                        _trades[trade.Order] = trade;
                        OnTradeChanged?.Invoke(trade, changeType);
                        _logger.LogDebug("Trade updated: Order={Order}", trade.Order);
                        break;
                    case Pulse.Abstractions.Models.TradeChangeType.Delete:
                        _trades.TryRemove(trade.Order, out _);
                        OnTradeChanged?.Invoke(trade, changeType);
                        _logger.LogDebug("Trade deleted: Order={Order}", trade.Order);
                        break;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling trade update. Type: {Type}", typ);
                // Don't rethrow - continue processing other events
            }
        }
        
        private async Task HealthMonitorLoopAsync(CancellationToken cancellationToken)
        {
            var interval = TimeSpan.FromSeconds(10);
            
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(interval, cancellationToken);
                    
                    if (_primaryConnection != null)
                    {
                        var isHealthy = IsConnectionHealthy(_primaryConnection);
                        if (!isHealthy)
                        {
                            _logger.LogWarning("Primary connection unhealthy, reconnecting...");
                            await ReconnectAsync(cancellationToken);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in health monitor loop");
                }
            }
        }
        
        private bool IsConnectionHealthy(MT4ManagerHandle connection)
        {
            try
            {
                return MT4ManagerAPI.CManagerInterface_Ping(
                    connection.DangerousGetHandle()) == MT4Constants.ReturnCodes.RET_OK;
            }
            catch
            {
                return false;
            }
        }
        
        private void UpdateHealthStatus(
            bool? isActive = null,
            DateTime? lastBidAskTime = null,
            string? error = null)
        {
            lock (_healthLock)
            {
                if (isActive.HasValue)
                    _healthStatus.IsActive = isActive.Value;
                if (lastBidAskTime.HasValue)
                    _healthStatus.LastBidAskTime = lastBidAskTime.Value;
                if (error != null)
                    _healthStatus.ErrorCount++;
                _healthStatus.LastUpdate = DateTime.UtcNow;
            }
        }
        
        public PumpHealthStatus GetHealthStatus()
        {
            lock (_healthLock)
            {
                return _healthStatus.Clone();
            }
        }
        
        /// <summary>
        /// Get all updated quotes from MT4
        /// Used by QuoteService to process quote updates
        /// </summary>
        public async Task<Dictionary<string, Quote>> GetUpdatedQuotesAsync()
        {
            var quotes = await GetSymbolInfoUpdatedAsync(MAX_SYMBOLS_PER_UPDATE);
            var result = new Dictionary<string, Quote>();
            
            foreach (var quote in quotes)
            {
                if (quote != null && !string.IsNullOrWhiteSpace(quote.Symbol))
                {
                    result[quote.Symbol] = quote;
                    _quotes[quote.Symbol] = quote;
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// Get single quote by symbol
        /// </summary>
        public Quote? GetQuote(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                return null;
            
            _quotes.TryGetValue(symbol, out var quote);
            return quote;
        }
        
        /// <summary>
        /// Get all cached quotes
        /// </summary>
        public Dictionary<string, Quote> GetAllQuotes()
        {
            return new Dictionary<string, Quote>(_quotes);
        }
        
        /// <summary>
        /// Get single trade by order ID
        /// </summary>
        public Trade? GetTrade(int order)
        {
            _trades.TryGetValue(order, out var trade);
            return trade;
        }
        
        /// <summary>
        /// Get all cached trades
        /// </summary>
        public Dictionary<int, Trade> GetAllTrades()
        {
            return new Dictionary<int, Trade>(_trades);
        }
        
        /// <summary>
        /// Get all trades for a specific account/login
        /// </summary>
        public Dictionary<int, Trade> GetTradesByLogin(int login)
        {
            return _trades.Values
                .Where(t => t.Login == login)
                .ToDictionary(t => t.Order);
        }
        
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping MarketManager");
            
            // Signal shutdown
            _shutdownCts.Cancel();
            
            // Wait for health monitor to finish (with timeout)
            if (_healthMonitorTask != null)
            {
                using var stopCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                stopCts.CancelAfter(TimeSpan.FromSeconds(10));
                try
                {
                    await _healthMonitorTask.WaitAsync(stopCts.Token);
                }
                catch (OperationCanceledException)
                {
                    _logger.LogWarning("Health monitor did not stop gracefully");
                }
            }
            
            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                if (_primaryConnection != null)
                {
                    // SafeHandle.Dispose() already calls ReleaseHandle() which calls Release
                    // Do NOT call Release explicitly
                    _primaryConnection.Dispose();
                    _primaryConnection = null;
                }
                
                // Clear global receiver
                PumpReceiverBridge.ClearGlobalReceiver();
            }
            finally
            {
                _connectionLock.Release();
            }
            
            await _connectionPool.DisposeAsync();
        }
        
        public void Dispose()
        {
            // Clear event handlers to prevent memory leaks
            OnQuoteUpdated = null;
            OnTradeChanged = null;
            OnUserUpdated = null;
            OnSymbolUpdated = null;
            OnGroupUpdated = null;
            
            _shutdownCts?.Cancel();
            _shutdownCts?.Dispose();
            _connectionLock?.Dispose();
            _pumpSemaphore?.Dispose();
            _primaryConnection?.Dispose();
            _rateLimiter?.Dispose();
        }
    }
}
#endif

