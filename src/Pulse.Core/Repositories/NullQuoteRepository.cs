using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Models;

namespace Pulse.Core.Repositories
{
    /// <summary>
    /// No-op quote repository used on platforms without MT4/MarketManager.
    /// </summary>
    public class NullQuoteRepository : IQuoteRepository
    {
        public Task<Dictionary<string, Quote>> GetUpdatedQuotesAsync()
        {
            return Task.FromResult(new Dictionary<string, Quote>());
        }

        public Task<Quote?> GetQuoteAsync(string symbol)
        {
            return Task.FromResult<Quote?>(null);
        }

        public Task<Dictionary<string, Quote>> GetAllQuotesAsync()
        {
            return Task.FromResult(new Dictionary<string, Quote>());
        }
    }
}


