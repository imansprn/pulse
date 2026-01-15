using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Pulse.Abstractions.Configuration;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Models;
using Pulse.MT4Manager.Wrapper.Contracts;
using Pulse.MT4Manager.Wrapper.Events;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Pulse.Core
{
    /// <summary>
    /// Manages MT4 market data connections with connection pooling,
    /// health monitoring, and real-time data pumping
    /// </summary>
    public class MarketManager : IHostedService, IDisposable
    {
        private string _serverAddr = string.Empty;
        private int _account;
        private string _password = string.Empty;
        private readonly ILogger<MarketManager> _logger;
        private readonly ConnectionConfig _config;
        private readonly IHealthCheckRegistry _healthRegistry;
        
        // Wrapper interfaces
        private readonly IMT4ConnectionFactory _connectionFactory;
        private readonly IMT4DataProvider _dataProvider;
        private readonly IMT4PumpReceiver _pumpReceiver;
        
        private IMT4ManagerConnection? _primaryConnection;
        private readonly SemaphoreSlim _connectionLock = new(1, 1);
        
        // Data caches (thread-safe)
        private readonly ConcurrentDictionary<int, User> _users = new();
        private readonly ConcurrentDictionary<int, Trade> _trades = new();
        private readonly ConcurrentDictionary<string, Quote> _quotes = new();
        private readonly ConcurrentDictionary<string, Symbol> _symbols = new();
        private readonly ConcurrentDictionary<string, Group> _groups = new();
        
        // Background tasks and cancellation
        private Task? _healthMonitorTask;
        private readonly CancellationTokenSource _shutdownCts = new();
        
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
            IHealthCheckRegistry healthRegistry,
            IMT4ConnectionFactory connectionFactory,
            IMT4DataProvider dataProvider,
            IMT4PumpReceiver pumpReceiver)
        {
            _logger = logger;
            _config = config;
            _healthRegistry = healthRegistry;
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
            _dataProvider = dataProvider ?? throw new ArgumentNullException(nameof(dataProvider));
            _pumpReceiver = pumpReceiver ?? throw new ArgumentNullException(nameof(pumpReceiver));
            
            // Subscribe to pump receiver events
            _pumpReceiver.QuoteUpdated += OnQuoteUpdatedFromPump;
            _pumpReceiver.TradeUpdated += OnTradeUpdatedFromPump;
            _pumpReceiver.UserUpdated += OnUserUpdatedFromPump;
            _pumpReceiver.SymbolUpdated += OnSymbolUpdatedFromPump;
            _pumpReceiver.GroupUpdated += OnGroupUpdatedFromPump;
            _pumpReceiver.PumpingStarted += OnPumpingStarted;
            _pumpReceiver.PumpingStopped += OnPumpingStopped;
        }
        
        public async Task StartAsync(string serverAddr, int account, string password, CancellationToken cancellationToken)
        {
            SetConnectionInfo(serverAddr, account, password);
            _logger.LogInformation("Starting MarketManager for {Server}", serverAddr);
            
            // Create primary connection
            _primaryConnection = await _connectionFactory.CreateConnectionAsync(
                serverAddr, account, password, cancellationToken);
            
            // Register health check
            _healthRegistry.Register("mt4_market", CheckHealth);
            
            // Start pumping
            await _pumpReceiver.StartPumpingAsync(cancellationToken);
            
            // Refresh initial data
            await RefreshAllDataAsync(cancellationToken);
            
            // Start background health monitor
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
        
        private async Task RefreshAllDataAsync(CancellationToken cancellationToken)
        {
            try
            {
                var quotesTask = _dataProvider.GetQuotesAsync(cancellationToken);
                var tradesTask = _dataProvider.GetTradesAsync(cancellationToken);
                var usersTask = _dataProvider.GetUsersAsync(cancellationToken);
                var symbolsTask = _dataProvider.GetSymbolsAsync(cancellationToken);
                var groupsTask = _dataProvider.GetGroupsAsync(cancellationToken);
                
                await Task.WhenAll(quotesTask, tradesTask, usersTask, symbolsTask, groupsTask);
                
                var quotes = await quotesTask;
                var trades = await tradesTask;
                var users = await usersTask;
                var symbols = await symbolsTask;
                var groups = await groupsTask;
                
                foreach (var quote in quotes.Values)
                {
                    _quotes[quote.Symbol] = quote;
                }
                
                foreach (var trade in trades.Values)
                {
                    _trades[trade.Order] = trade;
                }
                
                foreach (var user in users.Values)
                {
                    _users[user.Login] = user;
                }
                
                foreach (var symbol in symbols.Values)
                {
                    _symbols[symbol.Name] = symbol;
                }
                
                foreach (var group in groups.Values)
                {
                    _groups[group.Name] = group;
                }
                
                _logger.LogInformation(
                    "Refreshed data: {Quotes} quotes, {Trades} trades, {Users} users, {Symbols} symbols, {Groups} groups",
                    quotes.Count, trades.Count, users.Count, symbols.Count, groups.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error refreshing data");
            }
        }
        
        private void OnQuoteUpdatedFromPump(object? sender, QuoteUpdatedEventArgs e)
        {
            try
            {
                _quotes[e.Quote.Symbol] = e.Quote;
                OnQuoteUpdated?.Invoke(e.Quote);
                UpdateHealthStatus(lastBidAskTime: DateTime.UtcNow);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling quote update");
            }
        }
        
        private void OnTradeUpdatedFromPump(object? sender, TradeUpdatedEventArgs e)
        {
            try
            {
                switch (e.ChangeType)
                {
                    case TradeChangeType.Add:
                    case TradeChangeType.Update:
                        _trades[e.Trade.Order] = e.Trade;
                        break;
                    case TradeChangeType.Delete:
                        _trades.TryRemove(e.Trade.Order, out _);
                        break;
                }
                OnTradeChanged?.Invoke(e.Trade, e.ChangeType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling trade update");
            }
        }
        
        private void OnUserUpdatedFromPump(object? sender, UserUpdatedEventArgs e)
        {
            try
            {
                _users[e.User.Login] = e.User;
                OnUserUpdated?.Invoke(e.User);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling user update");
            }
        }
        
        private void OnSymbolUpdatedFromPump(object? sender, SymbolUpdatedEventArgs e)
        {
            try
            {
                _symbols[e.Symbol.Name] = e.Symbol;
                OnSymbolUpdated?.Invoke(e.Symbol);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling symbol update");
            }
        }
        
        private void OnGroupUpdatedFromPump(object? sender, GroupUpdatedEventArgs e)
        {
            try
            {
                _groups[e.Group.Name] = e.Group;
                OnGroupUpdated?.Invoke(e.Group);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling group update");
            }
        }
        
        private void OnPumpingStarted(object? sender, EventArgs e)
        {
            _logger.LogInformation("Pumping started");
            UpdateHealthStatus(isActive: true, error: null);
        }
        
        private void OnPumpingStopped(object? sender, EventArgs e)
        {
            _logger.LogWarning("Pumping stopped");
            UpdateHealthStatus(isActive: false, error: null);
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
                        var isHealthy = await _primaryConnection.PingAsync(cancellationToken);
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
        
        private async Task ReconnectAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Reconnecting to MT4");
            
            await _connectionLock.WaitAsync(cancellationToken);
            try
            {
                if (_primaryConnection != null)
                {
                    _primaryConnection.Dispose();
                    _primaryConnection = null;
                }
                
                _primaryConnection = await _connectionFactory.CreateConnectionAsync(
                    _serverAddr, _account, _password, cancellationToken);
            }
            finally
            {
                _connectionLock.Release();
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
            var quotes = await _dataProvider.GetQuotesAsync();
            foreach (var quote in quotes.Values)
            {
                _quotes[quote.Symbol] = quote;
            }
            return quotes;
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
            
            // Stop pumping
            await _pumpReceiver.StopPumpingAsync(cancellationToken);
            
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
                    _primaryConnection.Dispose();
                    _primaryConnection = null;
                }
            }
            finally
            {
                _connectionLock.Release();
            }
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
            _primaryConnection?.Dispose();
        }
    }
}
