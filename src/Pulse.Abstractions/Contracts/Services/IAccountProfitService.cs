using System.Collections.Generic;
using System.Threading.Tasks;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface IAccountProfitService
    {
        Task PumpAsync(List<object> accounts, string correlationId);
    }
}

