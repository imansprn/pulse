using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Contracts.Services;
using Pulse.Abstractions.Models;

namespace Pulse.Services
{
    public class TradeService : ITradeService
    {
        private readonly ILogger<TradeService> _logger;
        private readonly ISocketIOService? _socketService;
        
        public TradeService(
            ILogger<TradeService> logger,
            ISocketIOService? socketService = null)
        {
            _logger = logger;
            _socketService = socketService;
        }
        
        public Task PumpAsync(List<object> accounts, string correlationId)
        {
            _logger.LogDebug("Trade pump for {Count} accounts. CorrelationId: {CorrelationId}", 
                accounts?.Count ?? 0, correlationId);
            return Task.CompletedTask;
        }
        
        public Task CreateAsync(Trade trade, string correlationId)
        {
            _logger.LogInformation("Creating trade {Order}. CorrelationId: {CorrelationId}", 
                trade.Order, correlationId);
            return Task.CompletedTask;
        }
        
        public Task UpdateAsync(Trade trade, string correlationId)
        {
            _logger.LogInformation("Updating trade {Order}. CorrelationId: {CorrelationId}", 
                trade.Order, correlationId);
            return Task.CompletedTask;
        }
        
        public Task DeleteAsync(Trade trade, string correlationId)
        {
            _logger.LogInformation("Deleting trade {Order}. CorrelationId: {CorrelationId}", 
                trade.Order, correlationId);
            return Task.CompletedTask;
        }
        
        public async Task SendTradeAddedToSocketAsync(Trade trade, string correlationId)
        {
            if (_socketService != null)
            {
                await _socketService.EmitAsync("trade:added", new
                {
                    order = trade.Order,
                    symbol = trade.Symbol,
                    correlationId
                });
            }
        }
        
        public async Task SendTradeDeletedToSocketAsync(Trade trade, string correlationId)
        {
            if (_socketService != null)
            {
                await _socketService.EmitAsync("trade:deleted", new
                {
                    order = trade.Order,
                    symbol = trade.Symbol,
                    correlationId
                });
            }
        }
        
        public async Task SendTradeUpdatedToSocketAsync(Trade trade, string correlationId)
        {
            if (_socketService != null)
            {
                await _socketService.EmitAsync("trade:updated", new
                {
                    order = trade.Order,
                    symbol = trade.Symbol,
                    correlationId
                });
            }
        }
    }
}

