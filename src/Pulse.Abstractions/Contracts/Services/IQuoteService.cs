using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.Models;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface IQuoteService
    {
        Task PumpAsync(string correlationId);
        Task<Quote?> GetQuoteAsync(string symbol);
        Task<Dictionary<string, Quote>> GetAllQuotesAsync();
    }
}

