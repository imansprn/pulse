using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Models;

namespace Pulse.Core.Repositories
{
    /// <summary>
    /// Null implementation of ITradeRepository for non-Windows platforms
    /// Returns empty results without requiring MT4 connection
    /// </summary>
    public class NullTradeRepository : ITradeRepository
    {
        public Task<Trade?> GetTradeAsync(int order)
        {
            return Task.FromResult<Trade?>(null);
        }

        public Task<Dictionary<int, Trade>> GetAllTradesAsync()
        {
            return Task.FromResult(new Dictionary<int, Trade>());
        }

        public Task<Dictionary<int, Trade>> GetTradesByLoginAsync(int login)
        {
            return Task.FromResult(new Dictionary<int, Trade>());
        }
    }
}

