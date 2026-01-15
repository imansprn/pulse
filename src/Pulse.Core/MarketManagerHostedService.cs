using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool;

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
        private readonly MT4ConnectionPool? _connectionPool;
        
        public MarketManagerHostedService(
            MarketManager marketManager,
            ILogger<MarketManagerHostedService> logger,
            IConfiguration configuration,
            MT4ConnectionPool? connectionPool = null)
        {
            _marketManager = marketManager;
            _logger = logger;
            _configuration = configuration;
            _connectionPool = connectionPool;
        }
        
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting MarketManager hosted service");
            
            var serverAddr = _configuration["Metatrader:Host"] 
                ?? throw new InvalidOperationException("Metatrader:Host not configured");
            var account = _configuration.GetValue<int>("Metatrader:Account");
            var password = _configuration["Metatrader:Password"] 
                ?? throw new InvalidOperationException("Metatrader:Password not configured");
            
            // Initialize connection pool if provided
            if (_connectionPool != null)
            {
                await _connectionPool.InitializeAsync(serverAddr, account, password);
            }
            
            await _marketManager.StartAsync(serverAddr, account, password, cancellationToken);
            
            _logger.LogInformation("MarketManager hosted service started");
        }
        
        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping MarketManager hosted service");
            await _marketManager.StopAsync(cancellationToken);
            _connectionPool?.Dispose();
            _logger.LogInformation("MarketManager hosted service stopped");
        }
    }
}

