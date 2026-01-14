using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Pulse.Core
{
    /// <summary>
    /// Hosted service wrapper for PumpEventReceiver
    /// </summary>
    public class PumpEventReceiverHostedService : IHostedService
    {
        private readonly PumpEventReceiver _receiver;
        private readonly ILogger<PumpEventReceiverHostedService> _logger;
        
        public PumpEventReceiverHostedService(
            PumpEventReceiver receiver,
            ILogger<PumpEventReceiverHostedService> logger)
        {
            _receiver = receiver;
            _logger = logger;
        }
        
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting PumpEventReceiver hosted service");
            await _receiver.StartAsync(cancellationToken);
            _logger.LogInformation("PumpEventReceiver hosted service started");
        }
        
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping PumpEventReceiver hosted service");
            await _receiver.StopAsync(cancellationToken);
            _logger.LogInformation("PumpEventReceiver hosted service stopped");
        }
    }
}

