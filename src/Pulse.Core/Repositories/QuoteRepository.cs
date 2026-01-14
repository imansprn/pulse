#if WINDOWS
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Models;

namespace Pulse.Core.Repositories
{
    /// <summary>
    /// Quote repository backed by MT4 via MarketManager.
    /// Only available on Windows where MarketManager is active.
    /// </summary>
    public class QuoteRepository : IQuoteRepository
    {
        private readonly MarketManager _marketManager;
        private readonly ILogger<QuoteRepository> _logger;

        public QuoteRepository(MarketManager marketManager, ILogger<QuoteRepository> logger)
        {
            _marketManager = marketManager;
            _logger = logger;
        }

        public async Task<Dictionary<string, Quote>> GetUpdatedQuotesAsync()
        {
            return await _marketManager.GetUpdatedQuotesAsync();
        }

        public Task<Quote?> GetQuoteAsync(string symbol)
        {
            return Task.FromResult(_marketManager.GetQuote(symbol));
        }

        public Task<Dictionary<string, Quote>> GetAllQuotesAsync()
        {
            return Task.FromResult(_marketManager.GetAllQuotes());
        }
    }
}
#endif


