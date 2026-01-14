using System.Threading.Tasks;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface IChartService
    {
        Task PumpAsync(string correlationId);
    }
}

