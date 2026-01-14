using System.Threading.Tasks;

namespace Pulse.Abstractions.Contracts.Services
{
    /// <summary>
    /// Socket.IO service interface (implement based on your Socket.IO library)
    /// </summary>
    public interface ISocketIOService
    {
        Task EmitAsync(string eventName, object data);
    }
}

