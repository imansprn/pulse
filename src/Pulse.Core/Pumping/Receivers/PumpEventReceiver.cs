using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Pulse.MT4Api;
using Pulse.Abstractions.Configuration;
using Pulse.Abstractions.Contracts.Events;
using Pulse.Abstractions.Contracts.Services;
using Pulse.Abstractions.DTOs;
using Pulse.Abstractions.Models;
using Pulse.Core.Telemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Pulse.Core
{
    /// <summary>
    /// Routes MT4 pump events to appropriate services
    /// Implements backpressure and throttling for high-frequency events
    /// </summary>
    public class PumpEventReceiver : IPumpReceiver, IHostedService
    {
        private readonly IServiceProvider _services;
        private readonly ILogger<PumpEventReceiver> _logger;
        private readonly IConfiguration _config;
        private readonly IOptions<PumpingConfig> _pumpingConfig;
        
        // Backpressure channels
        private readonly Channel<Pulse.Abstractions.Contracts.Events.PumpEvent> _eventChannel;
        private readonly ChannelWriter<Pulse.Abstractions.Contracts.Events.PumpEvent> _eventWriter;
        private readonly ChannelReader<Pulse.Abstractions.Contracts.Events.PumpEvent> _eventReader;
        
        // Throttling
        private DateTime _lastBidAskPump = DateTime.MinValue;
        private readonly SemaphoreSlim _bidAskThrottle = new(1, 1);
        
        // Processing tasks
        private readonly List<Task> _processingTasks = new();
        private CancellationTokenSource? _cancellationTokenSource;
        
        // Metrics for dropped events
        private long _droppedEventCount = 0;
        

        public PumpEventReceiver(
            IServiceProvider services,
            ILogger<PumpEventReceiver> logger,
            IConfiguration config,
            IOptions<PumpingConfig> pumpingConfig)
        {
            _services = services;
            _logger = logger;
            _config = config;
            _pumpingConfig = pumpingConfig;
            
            // Create bounded channel for backpressure
            // CRITICAL: Use DropOldest instead of Wait to prevent blocking MT4 callback thread
            // If channel is full, drop oldest events rather than blocking (which would freeze MT4)
            const int EVENT_CHANNEL_CAPACITY = 10000;
            var options = new BoundedChannelOptions(EVENT_CHANNEL_CAPACITY)
            {
                FullMode = BoundedChannelFullMode.DropOldest, // Non-blocking - prevents MT4 freeze
                SingleReader = false,
                SingleWriter = true
            };
            
            var channel = Channel.CreateBounded<PumpEvent>(options);
            _eventChannel = channel;
            _eventWriter = channel.Writer;
            _eventReader = channel.Reader;
        }
        
        public void OnPump(int code, int typ, IntPtr data, IntPtr param)
        {
            // Non-blocking write to channel
            // CRITICAL: Never block in this callback - it runs on MT4's thread
            // WARNING: IntPtr data may become invalid if processing is delayed
            // For single-record events, consider marshaling immediately (see HandleUpdateTradesAsync)
            var pumpEvent = new Pulse.Abstractions.Contracts.Events.PumpEvent
            {
                Code = code,
                Type = typ,
                Data = data,
                Param = param,
                Timestamp = DateTime.UtcNow,
                CorrelationId = Guid.NewGuid().ToString()
            };
            
            // TryWrite is non-blocking - returns false if channel is full
            // With DropOldest mode, oldest events are automatically dropped
            if (!_eventWriter.TryWrite(pumpEvent))
            {
                // This should rarely happen with DropOldest mode, but log if it does
                var dropped = Interlocked.Increment(ref _droppedEventCount);
                PulseTelemetry.PumpEventsDropped.Add(1);
                _logger.LogWarning(
                    "Event channel full, dropping pump event {Code}. Total dropped: {Dropped}",
                    code, dropped);
            }
        }
        
        /// <summary>
        /// Get metrics for dropped events
        /// </summary>
        public long GetDroppedEventCount() => Interlocked.Read(ref _droppedEventCount);
        
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var token = _cancellationTokenSource.Token;
            
            // Start multiple processing workers
            int workerCount = _pumpingConfig.Value.WorkerCount;
            for (int i = 0; i < workerCount; i++)
            {
                var task = Task.Run(() => ProcessEventsAsync(token), token);
                _processingTasks.Add(task);
            }
            
            _logger.LogInformation("PumpEventReceiver started with {Count} workers", workerCount);
        }
        
        private async Task ProcessEventsAsync(CancellationToken cancellationToken)
        {
            await foreach (var pumpEvent in _eventReader.ReadAllAsync(cancellationToken))
            {
                try
                {
                    using var activity = StartActivity(pumpEvent);
                    await ProcessPumpEventAsync(pumpEvent);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, 
                        "Error processing pump event {Code}. CorrelationId: {CorrelationId}",
                        pumpEvent.Code, pumpEvent.CorrelationId);
                }
            }
        }
        
        private async Task ProcessPumpEventInternalAsync(PumpEvent pumpEvent)
        {
            switch (pumpEvent.Code)
            {
                case MT4Constants.PumpEvents.PUMP_START_PUMPING:
                    await HandleStartPumpingAsync(pumpEvent);
                    break;
                case MT4Constants.PumpEvents.PUMP_STOP_PUMPING:
                    await HandleStopPumpingAsync(pumpEvent);
                    break;
                case MT4Constants.PumpEvents.PUMP_UPDATE_BIDASK:
                    await HandleUpdateBidAskAsync(pumpEvent);
                    break;
                case MT4Constants.PumpEvents.PUMP_UPDATE_TRADES:
                    await HandleUpdateTradesAsync(pumpEvent);
                    break;
                case MT4Constants.PumpEvents.PUMP_UPDATE_USERS:
                    await HandleUpdateUsersAsync(pumpEvent);
                    break;
                case MT4Constants.PumpEvents.PUMP_UPDATE_GROUPS:
                    await HandleUpdateGroupsAsync(pumpEvent);
                    break;
                case MT4Constants.PumpEvents.PUMP_UPDATE_SYMBOLS:
                    await HandleUpdateSymbolsAsync(pumpEvent);
                    break;
                case MT4Constants.PumpEvents.PUMP_UPDATE_ONLINE:
                    await HandleUpdateOnlineAsync(pumpEvent);
                    break;
            }
        }
        
        private Activity? StartActivity(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            // Create activity for distributed tracing (if using OpenTelemetry)
            // This is optional but recommended for production
            var activity = Telemetry.PulseTelemetry.ActivitySource.StartActivity(
                $"ProcessPumpEvent",
                ActivityKind.Internal);
            activity?.SetTag("correlation.id", pumpEvent.CorrelationId);
            activity?.SetTag("pump.code", pumpEvent.Code);
            activity?.SetTag("pump.type", pumpEvent.Type);
            activity?.SetTag("timestamp", pumpEvent.Timestamp.ToString("O"));
            return activity;
        }
        
        private async Task ProcessPumpEventAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            var startTime = Stopwatch.GetTimestamp();
            
            try
            {
                await ProcessPumpEventInternalAsync(pumpEvent);
                
                PulseTelemetry.PumpEventsProcessed.Add(1,
                    new System.Collections.Generic.KeyValuePair<string, object?>("code", pumpEvent.Code));
            }
            finally
            {
                var elapsed = Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;
                PulseTelemetry.EventProcessingLatency.Record(elapsed,
                    new System.Collections.Generic.KeyValuePair<string, object?>("code", pumpEvent.Code));
            }
        }
        
        private async Task HandleStartPumpingAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            _logger.LogInformation("Pump started. CorrelationId: {CorrelationId}", pumpEvent.CorrelationId);
            
            // Update pump status - implementation depends on health check service
        }
        
        private async Task HandleStopPumpingAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            _logger.LogWarning("Pump stopped. CorrelationId: {CorrelationId}", pumpEvent.CorrelationId);
            
            using var scope = _services.CreateScope();
            var authService = scope.ServiceProvider.GetService<IAuthService>();
            if (authService != null)
            {
                await authService.ClearMtApiAsync(pumpEvent.CorrelationId);
            }
        }
        
        private async Task HandleUpdateUsersAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            if (!_pumpingConfig.Value.UpdateUsers.IsEnabled)
                return;
            
            if (pumpEvent.Data == IntPtr.Zero)
                return;
            
            // Marshal immediately to avoid IntPtr becoming invalid
            User user;
            try
            {
                user = MT4Marshal.MarshalUserRecord(pumpEvent.Data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to marshal user record. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
                return;
            }
            
            using var scope = _services.CreateScope();
            var accountService = scope.ServiceProvider.GetService<IAccountService>();
            
            if (accountService == null)
                return;
            
            var accountRequest = new AccountRequest
            {
                AccountNo = user.Login.ToString(),
                Group = user.Group
            };
            
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                await accountService.PumpAsync(accountRequest, pumpEvent.CorrelationId).WaitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("User processing timeout. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
            }
        }
        
        private async Task HandleUpdateGroupsAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            if (!_pumpingConfig.Value.UpdateGroups.IsEnabled)
                return;
            
            if (pumpEvent.Data == IntPtr.Zero)
                return;
            
            using var scope = _services.CreateScope();
            var groupService = scope.ServiceProvider.GetService<IGroupService>();
            
            if (groupService == null)
                return;
            
            // Marshal group data - for now, create empty group
            // Full implementation would marshal from data pointer
            var group = new Group();
            await groupService.SendGroupAsync(group, pumpEvent.CorrelationId);
        }
        
        private async Task HandleUpdateSymbolsAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            if (!_pumpingConfig.Value.UpdateSymbols.IsEnabled)
                return;
            
            if (pumpEvent.Data == IntPtr.Zero)
                return;
            
            // Marshal immediately to avoid IntPtr becoming invalid
            Symbol symbol;
            try
            {
                symbol = MT4Marshal.MarshalConSymbol(pumpEvent.Data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to marshal symbol record. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
                return;
            }
            
            using var scope = _services.CreateScope();
            var symbolService = scope.ServiceProvider.GetService<ISymbolService>();
            
            if (symbolService == null)
                return;
            
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                await symbolService.SendSymbolsAsync(symbol, pumpEvent.CorrelationId).WaitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Symbol processing timeout. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
            }
        }
        
        private async Task HandleUpdateOnlineAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            if (!_pumpingConfig.Value.UpdateOnline.IsEnabled)
                return;
            
            if (pumpEvent.Data == IntPtr.Zero)
                return;
            
            // Marshal immediately to avoid IntPtr becoming invalid
            OnlineUser onlineUser;
            try
            {
                onlineUser = MT4Marshal.MarshalOnlineRecord(pumpEvent.Data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to marshal online user record. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
                return;
            }
            
            using var scope = _services.CreateScope();
            var userService = scope.ServiceProvider.GetService<IUserService>();
            
            if (userService == null)
                return;
            
            var userRequest = new UserRequest
            {
                AccountNo = onlineUser.Login.ToString(),
                Group = onlineUser.Group,
                IP = onlineUser.Ip
            };
            
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                await userService.PumpAsync(userRequest, pumpEvent.CorrelationId).WaitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Online user processing timeout. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
            }
        }
        
        private async Task HandleUpdateBidAskAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            if (!_pumpingConfig.Value.UpdateBidAsk.IsEnabled)
                return;
            
            // Throttle high-frequency BIDASK updates
            await _bidAskThrottle.WaitAsync();
            try
            {
                var minInterval = TimeSpan.FromMilliseconds(
                    _pumpingConfig.Value.BidAskMinInterval);
                
                if (DateTime.UtcNow - _lastBidAskPump < minInterval)
                {
                    return; // Skip this update
                }
                
                _lastBidAskPump = DateTime.UtcNow;
                
                using var scope = _services.CreateScope();
                var quoteService = scope.ServiceProvider.GetService<IQuoteService>();
                var chartService = scope.ServiceProvider.GetService<IChartService>();
                
                // Process quotes (always)
                if (quoteService != null)
                {
                    await quoteService.PumpAsync(pumpEvent.CorrelationId);
                }
                
                // Process charts (if enabled)
                if (_pumpingConfig.Value.Worker.Chart.IsEnabled && chartService != null)
                {
                    _ = chartService.PumpAsync(pumpEvent.CorrelationId); // Fire and forget
                }
                
                // Process account/trade profits (throttled)
                var accountService = scope.ServiceProvider.GetService<IAccountService>();
                var accountProfitService = scope.ServiceProvider.GetService<IAccountProfitService>();
                var tradeService = scope.ServiceProvider.GetService<ITradeService>();
                
                if (accountService != null)
                {
                    var onlineAccounts = await accountService.GetOnlineAccountsAsync();
                    
                    var tasks = new List<Task>();
                    if (accountProfitService != null)
                    {
                        tasks.Add(accountProfitService.PumpAsync(onlineAccounts, pumpEvent.CorrelationId));
                    }
                    if (tradeService != null)
                    {
                        tasks.Add(tradeService.PumpAsync(onlineAccounts, pumpEvent.CorrelationId));
                    }
                    
                    if (tasks.Count > 0)
                    {
                        await Task.WhenAll(tasks);
                    }
                }
            }
            finally
            {
                _bidAskThrottle.Release();
            }
        }
        
        private async Task HandleUpdateTradesAsync(Pulse.Abstractions.Contracts.Events.PumpEvent pumpEvent)
        {
            if (!_pumpingConfig.Value.UpdateTrades.IsEnabled)
                return;
            
            if (pumpEvent.Data == IntPtr.Zero)
                return;
            
            // CRITICAL: Marshal immediately to avoid IntPtr becoming invalid
            // MT4 may free the memory after callback returns
            Trade trade;
            try
            {
                trade = MT4Marshal.MarshalTradeRecord(pumpEvent.Data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to marshal trade record. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
                return;
            }
            
            using var scope = _services.CreateScope();
            var tradeService = scope.ServiceProvider.GetService<ITradeService>();
            
            if (tradeService == null)
                return;
            
            var changeType = (Pulse.Abstractions.Models.TradeChangeType)pumpEvent.Type;
            
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            
            try
            {
                switch (changeType)
                {
                    case Pulse.Abstractions.Models.TradeChangeType.Add:
                        var addTasks = new List<Task>();
                        addTasks.Add(tradeService.CreateAsync(trade, pumpEvent.CorrelationId));
                        addTasks.Add(tradeService.SendTradeAddedToSocketAsync(trade, pumpEvent.CorrelationId));
                        await Task.WhenAll(addTasks).WaitAsync(cts.Token);
                        break;
                    case Pulse.Abstractions.Models.TradeChangeType.Update:
                        await tradeService.UpdateAsync(trade, pumpEvent.CorrelationId).WaitAsync(cts.Token);
                        break;
                    case Pulse.Abstractions.Models.TradeChangeType.Delete:
                        var deleteTasks = new List<Task>();
                        deleteTasks.Add(tradeService.DeleteAsync(trade, pumpEvent.CorrelationId));
                        deleteTasks.Add(tradeService.SendTradeDeletedToSocketAsync(trade, pumpEvent.CorrelationId));
                        await Task.WhenAll(deleteTasks).WaitAsync(cts.Token);
                        break;
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Trade processing timeout. CorrelationId: {CorrelationId}", 
                    pumpEvent.CorrelationId);
            }
        }
        
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping PumpEventReceiver");
            
            _eventWriter.Complete();
            _cancellationTokenSource?.Cancel();
            
            // Add timeout for graceful shutdown
            using var shutdownCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            shutdownCts.CancelAfter(TimeSpan.FromSeconds(30));
            
            try
            {
                await Task.WhenAll(_processingTasks).WaitAsync(shutdownCts.Token);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Shutdown timeout - forcing stop");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during shutdown");
            }
            
            _bidAskThrottle?.Dispose();
            _cancellationTokenSource?.Dispose();
            
            _logger.LogInformation("PumpEventReceiver stopped");
        }
    }
}

