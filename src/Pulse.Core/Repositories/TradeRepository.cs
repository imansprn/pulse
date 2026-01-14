#if WINDOWS
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Contracts.Data;
using Pulse.Abstractions.Models;

namespace Pulse.Core.Repositories
{
    /// <summary>
    /// Repository implementation that wraps MarketManager's trade cache
    /// </summary>
    public class TradeRepository : ITradeRepository
    {
        private readonly MarketManager _marketManager;
        private readonly ILogger<TradeRepository> _logger;

        public TradeRepository(MarketManager marketManager, ILogger<TradeRepository> logger)
        {
            _marketManager = marketManager ?? throw new System.ArgumentNullException(nameof(marketManager));
            _logger = logger ?? throw new System.ArgumentNullException(nameof(logger));
        }

        public Task<Trade?> GetTradeAsync(int order)
        {
            return Task.FromResult(_marketManager.GetTrade(order));
        }

        public Task<Dictionary<int, Trade>> GetAllTradesAsync()
        {
            return Task.FromResult(_marketManager.GetAllTrades());
        }

        public Task<Dictionary<int, Trade>> GetTradesByLoginAsync(int login)
        {
            return Task.FromResult(_marketManager.GetTradesByLogin(login));
        }
    }
}
#endif

