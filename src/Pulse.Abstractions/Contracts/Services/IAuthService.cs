using System.Threading.Tasks;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface IAuthService
    {
        Task ClearMtApiAsync(string correlationId);
    }
}

