using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.Models;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface ITradeService
    {
        Task PumpAsync(List<object> accounts, string correlationId);
        Task CreateAsync(Trade trade, string correlationId);
        Task UpdateAsync(Trade trade, string correlationId);
        Task DeleteAsync(Trade trade, string correlationId);
        Task SendTradeAddedToSocketAsync(Trade trade, string correlationId);
        Task SendTradeDeletedToSocketAsync(Trade trade, string correlationId);
        Task SendTradeUpdatedToSocketAsync(Trade trade, string correlationId);
    }
}

