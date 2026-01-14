#if WINDOWS
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Pulse.Core
{
    /// <summary>
    /// Hosted service wrapper for MarketManager
    /// </summary>
    public class MarketManagerHostedService : IHostedService
    {
        private readonly MarketManager _marketManager;
        private readonly ILogger<MarketManagerHostedService> _logger;
        private readonly IConfiguration _configuration;
        
        public MarketManagerHostedService(
            MarketManager marketManager,
            ILogger<MarketManagerHostedService> logger,
            IConfiguration configuration)
        {
            _marketManager = marketManager;
            _logger = logger;
            _configuration = configuration;
        }
        
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting MarketManager hosted service");
            
            var serverAddr = _configuration["Metatrader:Host"] 
                ?? throw new InvalidOperationException("Metatrader:Host not configured");
            var account = _configuration.GetValue<int>("Metatrader:Account");
            var password = _configuration["Metatrader:Password"] 
                ?? throw new InvalidOperationException("Metatrader:Password not configured");
            
            await _marketManager.StartAsync(serverAddr, account, password, cancellationToken);
            
            _logger.LogInformation("MarketManager hosted service started");
        }
        
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping MarketManager hosted service");
            await _marketManager.StopAsync(cancellationToken);
            _logger.LogInformation("MarketManager hosted service stopped");
        }
    }
}
#endif

