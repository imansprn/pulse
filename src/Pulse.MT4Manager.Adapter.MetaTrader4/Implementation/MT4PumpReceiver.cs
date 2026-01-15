using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Models;
using Pulse.MT4Manager.Wrapper.Contracts;
using Pulse.MT4Manager.Wrapper.Events;
using Pulse.MT4Manager.Wrapper.Exceptions;
using Pulse.MT4Manager.Adapter.MetaTrader4.Mappers;
using Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Implementation
{
    /// <summary>
    /// MT4 pump receiver implementation using MetaTrader4.Manager.Wrapper
    /// </summary>
    public class MT4PumpReceiver : IMT4PumpReceiver
    {
        private readonly ClrWrapper _wrapper;
        private readonly ILogger<MT4PumpReceiver> _logger;
        private readonly Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool.MT4ConnectionPool? _connectionPool;
        private bool _isPumping = false;
        private bool _disposed = false;
        private readonly object _lock = new object();

        /// <summary>
        /// Initializes a new instance of MT4PumpReceiver with a connection pool
        /// </summary>
        /// <param name="connectionPool">Connection pool to get ClrWrapper instances from</param>
        /// <param name="logger">Logger</param>
        public MT4PumpReceiver(
            Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool.MT4ConnectionPool connectionPool,
            ILogger<MT4PumpReceiver> logger)
        {
            if (connectionPool == null)
                throw new ArgumentNullException(nameof(connectionPool));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _connectionPool = connectionPool;
            
            // Get a connection from pool for pumping
            _wrapper = connectionPool.GetConnectionAsync().GetAwaiter().GetResult();
            
            // Subscribe to wrapper events
            SubscribeToEvents();
        }
        
        /// <summary>
        /// Initializes a new instance of MT4PumpReceiver with a specific wrapper
        /// </summary>
        /// <param name="wrapper">ClrWrapper instance</param>
        /// <param name="logger">Logger</param>
        public MT4PumpReceiver(ClrWrapper wrapper, ILogger<MT4PumpReceiver> logger)
        {
            _wrapper = wrapper ?? throw new ArgumentNullException(nameof(wrapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _connectionPool = null;
            
            // Subscribe to wrapper events
            SubscribeToEvents();
        }
        
        private void SubscribeToEvents()
        {

            _wrapper.PumpingStarted += OnWrapperPumpingStarted;
            _wrapper.PumpingStopped += OnWrapperPumpingStopped;
            _wrapper.BidAskUpdated += OnWrapperBidAskUpdated;
            _wrapper.TradeAdded += OnWrapperTradeAdded;
            _wrapper.TradeUpdated += OnWrapperTradeUpdated;
            _wrapper.TradeClosed += OnWrapperTradeClosed;
            _wrapper.TradeDeleted += OnWrapperTradeDeleted;
            _wrapper.UserUpdated += OnWrapperUserUpdated;
            _wrapper.SymbolUpdated += OnWrapperSymbolUpdated;
            _wrapper.GroupUpdated += OnWrapperGroupUpdated;
        }

        /// <inheritdoc />
        public bool IsPumping
        {
            get
            {
                lock (_lock)
                {
                    return _isPumping;
                }
            }
        }

        /// <inheritdoc />
        public event EventHandler<QuoteUpdatedEventArgs>? QuoteUpdated;

        /// <inheritdoc />
        public event EventHandler<TradeUpdatedEventArgs>? TradeUpdated;

        /// <inheritdoc />
        public event EventHandler<UserUpdatedEventArgs>? UserUpdated;

        /// <inheritdoc />
        public event EventHandler<SymbolUpdatedEventArgs>? SymbolUpdated;

        /// <inheritdoc />
        public event EventHandler<GroupUpdatedEventArgs>? GroupUpdated;

        /// <inheritdoc />
        public event EventHandler? PumpingStarted;

        /// <inheritdoc />
        public event EventHandler? PumpingStopped;

        /// <inheritdoc />
        public async Task StartPumpingAsync(CancellationToken cancellationToken = default)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(MT4PumpReceiver));

            try
            {
                await Task.Run(() =>
                {
                    var result = _wrapper.PumpingSwitchEx();
                    if (result != 0)
                    {
                        throw new MT4OperationException(
                            $"Failed to start pumping. Error code: {result}",
                            result);
                    }

                    lock (_lock)
                    {
                        _isPumping = true;
                    }

                    _logger.LogInformation("Pumping started");
                }, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (!(ex is MT4OperationException))
            {
                throw new MT4OperationException("Error starting pumping", ex);
            }
        }

        /// <inheritdoc />
        public async Task StopPumpingAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await Task.Run(() =>
                {
                    // Note: ClrWrapper doesn't have a StopPumping method
                    // Pumping stops when the connection is closed or disposed
                    lock (_lock)
                    {
                        _isPumping = false;
                    }

                    _logger.LogInformation("Pumping stopped");
                }, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stopping pumping");
                throw;
            }
        }

        private void OnWrapperPumpingStarted(object? sender, EventArgs e)
        {
            lock (_lock)
            {
                _isPumping = true;
            }
            PumpingStarted?.Invoke(this, EventArgs.Empty);
            _logger.LogDebug("Pumping started event received");
        }

        private void OnWrapperPumpingStopped(object? sender, EventArgs e)
        {
            lock (_lock)
            {
                _isPumping = false;
            }
            PumpingStopped?.Invoke(this, EventArgs.Empty);
            _logger.LogDebug("Pumping stopped event received");
        }

        private void OnWrapperBidAskUpdated(object? sender, EventArgs e)
        {
            try
            {
                // When bid/ask is updated, we need to get the updated quotes
                // This is done asynchronously to avoid blocking the event handler
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var symbolInfos = _wrapper.SymbolInfoUpdated();
                        if (symbolInfos != null)
                        {
                            foreach (var symbolInfo in symbolInfos)
                            {
                                if (symbolInfo != null && !string.IsNullOrEmpty(symbolInfo.Symbol))
                                {
                                    try
                                    {
                                        var quote = QuoteMapper.Map(symbolInfo);
                                        QuoteUpdated?.Invoke(this, new QuoteUpdatedEventArgs(quote));
                                    }
                                    catch (Exception ex)
                                    {
                                        _logger.LogWarning(ex, "Error mapping quote for symbol {Symbol}", symbolInfo.Symbol);
                                    }
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing bid/ask update");
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling bid/ask update event");
            }
        }

        private void OnWrapperTradeAdded(object? sender, TradeRecord tradeRecord)
        {
            try
            {
                if (tradeRecord != null)
                {
                    var trade = TradeMapper.Map(tradeRecord);
                    TradeUpdated?.Invoke(this, new TradeUpdatedEventArgs(trade, TradeChangeType.Add));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling trade added event");
            }
        }

        private void OnWrapperTradeUpdated(object? sender, TradeRecord tradeRecord)
        {
            try
            {
                if (tradeRecord != null)
                {
                    var trade = TradeMapper.Map(tradeRecord);
                    TradeUpdated?.Invoke(this, new TradeUpdatedEventArgs(trade, TradeChangeType.Update));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling trade updated event");
            }
        }

        private void OnWrapperTradeClosed(object? sender, TradeRecord tradeRecord)
        {
            try
            {
                if (tradeRecord != null)
                {
                    var trade = TradeMapper.Map(tradeRecord);
                    TradeUpdated?.Invoke(this, new TradeUpdatedEventArgs(trade, TradeChangeType.Delete));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling trade closed event");
            }
        }

        private void OnWrapperTradeDeleted(object? sender, TradeRecord tradeRecord)
        {
            try
            {
                if (tradeRecord != null)
                {
                    var trade = TradeMapper.Map(tradeRecord);
                    TradeUpdated?.Invoke(this, new TradeUpdatedEventArgs(trade, TradeChangeType.Delete));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling trade deleted event");
            }
        }

        private void OnWrapperUserUpdated(object? sender, UserRecord userRecord)
        {
            try
            {
                if (userRecord != null)
                {
                    var user = UserMapper.Map(userRecord);
                    UserUpdated?.Invoke(this, new UserUpdatedEventArgs(user));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling user updated event");
            }
        }

        private void OnWrapperSymbolUpdated(object? sender, Configuration.Symbol symbol)
        {
            try
            {
                if (symbol != null)
                {
                    var mappedSymbol = SymbolMapper.Map(symbol);
                    SymbolUpdated?.Invoke(this, new SymbolUpdatedEventArgs(mappedSymbol));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling symbol updated event");
            }
        }

        private void OnWrapperGroupUpdated(object? sender, Configuration.Group group)
        {
            try
            {
                if (group != null)
                {
                    var mappedGroup = GroupMapper.Map(group);
                    GroupUpdated?.Invoke(this, new GroupUpdatedEventArgs(mappedGroup));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling group updated event");
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
                return;

            try
            {
                // Unsubscribe from events
                _wrapper.PumpingStarted -= OnWrapperPumpingStarted;
                _wrapper.PumpingStopped -= OnWrapperPumpingStopped;
                _wrapper.BidAskUpdated -= OnWrapperBidAskUpdated;
                _wrapper.TradeAdded -= OnWrapperTradeAdded;
                _wrapper.TradeUpdated -= OnWrapperTradeUpdated;
                _wrapper.TradeClosed -= OnWrapperTradeClosed;
                _wrapper.TradeDeleted -= OnWrapperTradeDeleted;
                _wrapper.UserUpdated -= OnWrapperUserUpdated;
                _wrapper.SymbolUpdated -= OnWrapperSymbolUpdated;
                _wrapper.GroupUpdated -= OnWrapperGroupUpdated;

                // Clear event handlers
                QuoteUpdated = null;
                TradeUpdated = null;
                UserUpdated = null;
                SymbolUpdated = null;
                GroupUpdated = null;
                PumpingStarted = null;
                PumpingStopped = null;

                lock (_lock)
                {
                    _isPumping = false;
                }
                
                // Return connection to pool if it came from pool
                if (_connectionPool != null)
                {
                    _connectionPool.ReturnConnection(_wrapper);
                }
                // Otherwise, wrapper will be disposed by its owner
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing MT4PumpReceiver");
            }
            finally
            {
                _disposed = true;
            }
        }
    }
}
