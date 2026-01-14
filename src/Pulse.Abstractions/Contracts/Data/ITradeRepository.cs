using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.Models;

namespace Pulse.Abstractions.Contracts.Data
{
    /// <summary>
    /// Repository for trade/order data access
    /// Abstracts trade storage and retrieval from business services
    /// </summary>
    public interface ITradeRepository
    {
        /// <summary>
        /// Get a single trade by order ID
        /// </summary>
        Task<Trade?> GetTradeAsync(int order);
        
        /// <summary>
        /// Get all cached trades
        /// </summary>
        Task<Dictionary<int, Trade>> GetAllTradesAsync();
        
        /// <summary>
        /// Get all trades for a specific account/login
        /// </summary>
        Task<Dictionary<int, Trade>> GetTradesByLoginAsync(int login);
    }
}

