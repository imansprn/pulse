using System.Threading.Tasks;

namespace Pulse.Abstractions.Contracts.Data
{
    /// <summary>
    /// Registry for health check callbacks
    /// </summary>
    public interface IHealthCheckRegistry
    {
        void Register(string name, Func<Task<bool>> check);
        Task<bool> CheckHealthAsync(string name);
    }
}

