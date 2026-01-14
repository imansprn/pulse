using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.Models;

namespace Pulse.Abstractions.Contracts.Data
{
    public interface IQuoteRepository
    {
        Task<Dictionary<string, Quote>> GetUpdatedQuotesAsync();
        Task<Quote?> GetQuoteAsync(string symbol);
        Task<Dictionary<string, Quote>> GetAllQuotesAsync();
    }
}


