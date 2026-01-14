using System.Threading.Tasks;
using Pulse.Abstractions.DTOs;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface IUserService
    {
        Task PumpAsync(UserRequest request, string correlationId);
    }
}

