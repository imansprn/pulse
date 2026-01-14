using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

using Pulse.Abstractions.Contracts.Services;

namespace Pulse.Services
{
    public class ChartService : IChartService
    {
        private readonly ILogger<ChartService> _logger;
        
        public ChartService(ILogger<ChartService> logger)
        {
            _logger = logger;
        }
        
        public Task PumpAsync(string correlationId)
        {
            _logger.LogDebug("Chart pump. CorrelationId: {CorrelationId}", correlationId);
            return Task.CompletedTask;
        }
    }
}

