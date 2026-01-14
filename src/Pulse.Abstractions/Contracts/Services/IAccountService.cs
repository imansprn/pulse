using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.DTOs;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface IAccountService
    {
        Task<List<object>> GetOnlineAccountsAsync();
        Task PumpAsync(AccountRequest request, string correlationId);
    }
}

