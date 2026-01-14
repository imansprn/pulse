using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Contracts.Services;
using Pulse.Abstractions.Models;

namespace Pulse.Services
{
    /// <summary>
    /// Service for managing real-time quote updates
    /// Handles quote caching, persistence, and broadcasting
    /// </summary>
    public class QuoteService : IQuoteService, IDisposable
    {
        private readonly IQuoteRepository _quoteRepository;
#if WINDOWS
        private readonly Pulse.Core.MarketManager? _marketManager;
#else
        private readonly object? _marketManager;
#endif
        private readonly ILogger<QuoteService> _logger;
        private readonly ISocketIOService? _socketService;
        
        public QuoteService(
            IQuoteRepository quoteRepository,
            ILogger<QuoteService> logger,
            ISocketIOService? socketService = null)
        {
            _quoteRepository = quoteRepository ?? throw new ArgumentNullException(nameof(quoteRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _socketService = socketService;
        }
        
#if WINDOWS
        public QuoteService(
            IQuoteRepository quoteRepository,
            Pulse.Core.MarketManager marketManager,
            ILogger<QuoteService> logger,
            ISocketIOService? socketService = null)
            : this(quoteRepository, logger, socketService)
        {
            _marketManager = marketManager ?? throw new ArgumentNullException(nameof(marketManager));
            
            // Subscribe to quote updates from MarketManager
            _marketManager.OnQuoteUpdated += HandleQuoteUpdated;
        }
#endif
        
        public async Task PumpAsync(string correlationId)
        {
            using var scope = _logger.BeginScope(new Dictionary<string, object>
            {
                ["CorrelationId"] = correlationId,
                ["Operation"] = "QuotePump"
            });
            
            try
            {
                // Get all updated quotes from repository
                var quotes = await _quoteRepository.GetUpdatedQuotesAsync();
                
                if (quotes.Count == 0)
                {
                    _logger.LogDebug("No updated quotes to process");
                    return;
                }
                
                _logger.LogDebug("Processing {Count} updated quotes", quotes.Count);
                
                // Broadcast to Socket.IO clients
                await BroadcastQuotesAsync(quotes, correlationId);
                
                _logger.LogInformation(
                    "Successfully processed {Count} quotes. CorrelationId: {CorrelationId}",
                    quotes.Count, correlationId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error processing quote pump. CorrelationId: {CorrelationId}",
                    correlationId);
                throw;
            }
        }
        
        public async Task<Quote?> GetQuoteAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
            {
                _logger.LogWarning("GetQuoteAsync called with null or empty symbol");
                return null;
            }
            
            try
            {
                var quote = await _quoteRepository.GetQuoteAsync(symbol);
                if (quote == null)
                {
                    _logger.LogDebug("Quote not found for symbol {Symbol}", symbol);
                }
                return quote;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting quote for symbol {Symbol}", symbol);
                return null;
            }
        }
        
        public async Task<Dictionary<string, Quote>> GetAllQuotesAsync()
        {
            try
            {
                return await _quoteRepository.GetAllQuotesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all quotes");
                return new Dictionary<string, Quote>();
            }
        }
        
        private void HandleQuoteUpdated(Quote quote)
        {
            // This is called from MarketManager when individual quote updates
            // Fire and forget - don't block the pump callback thread
            _ = Task.Run(async () =>
            {
                try
                {
                    await UpdateSingleQuoteAsync(quote, Guid.NewGuid().ToString());
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error handling quote update for {Symbol}", quote.Symbol);
                }
            });
        }
        
        private async Task UpdateSingleQuoteAsync(Quote quote, string correlationId)
        {
            if (quote == null || string.IsNullOrWhiteSpace(quote.Symbol))
            {
                _logger.LogWarning("Invalid quote in UpdateSingleQuoteAsync");
                return;
            }
            
            // Broadcast to Socket.IO
            if (_socketService != null)
            {
                await _socketService.EmitAsync("quote:updated", new
                {
                    symbol = quote.Symbol,
                    bid = quote.Bid,
                    ask = quote.Ask,
                    timestamp = quote.LastTime,
                    correlationId
                });
            }
        }
        
        private async Task BroadcastQuotesAsync(
            Dictionary<string, Quote> quotes,
            string correlationId)
        {
            if (quotes == null || quotes.Count == 0 || _socketService == null)
                return;
            
            var quoteDtos = quotes
                .Where(kvp => kvp.Value != null && !string.IsNullOrWhiteSpace(kvp.Key))
                .Select(kvp => new
                {
                    symbol = kvp.Value.Symbol,
                    bid = kvp.Value.Bid,
                    ask = kvp.Value.Ask,
                    spread = kvp.Value.Spread,
                    timestamp = kvp.Value.LastTime,
                    correlationId
                })
                .ToArray();
            
            if (quoteDtos.Length == 0)
                return;
            
            await _socketService.EmitAsync("quotes:batch", new
            {
                quotes = quoteDtos,
                count = quoteDtos.Length,
                correlationId
            });
            
            _logger.LogDebug(
                "Broadcasted {Count} quotes to Socket.IO. CorrelationId: {CorrelationId}",
                quotes.Count, correlationId);
        }
        
        public void Dispose()
        {
            // Unsubscribe from events to prevent memory leaks
#if WINDOWS
            if (_marketManager != null)
            {
                ((Pulse.Core.MarketManager)_marketManager).OnQuoteUpdated -= HandleQuoteUpdated;
            }
#endif
        }
    }
}

