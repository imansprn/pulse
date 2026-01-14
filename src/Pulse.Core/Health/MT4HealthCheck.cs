#if WINDOWS
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Contracts.Data;

namespace Pulse.Core.Health
{
    /// <summary>
    /// Health check for MT4 connection
    /// </summary>
    public class MT4HealthCheck : IHealthCheck
    {
        private readonly MarketManager? _marketManager;
        private readonly ILogger<MT4HealthCheck> _logger;
        
        public MT4HealthCheck(
            ILogger<MT4HealthCheck> logger)
        {
            _logger = logger;
        }
        
        public MT4HealthCheck(
            MarketManager marketManager,
            ILogger<MT4HealthCheck> logger)
        {
            _marketManager = marketManager;
            _logger = logger;
        }
        
        public Task<HealthCheckResult> CheckHealthAsync(
            HealthCheckContext context,
            CancellationToken cancellationToken = default)
        {
            try
            {
                if (_marketManager == null)
                {
                    return Task.FromResult(HealthCheckResult.Unhealthy(
                        "MarketManager not available"));
                }
                
                var healthStatus = _marketManager.GetHealthStatus();
                
                if (!healthStatus.IsActive)
                {
                    return Task.FromResult(HealthCheckResult.Unhealthy(
                        "MT4 pump is not active"));
                }
                
                if (!healthStatus.IsHealthy())
                {
                    return Task.FromResult(HealthCheckResult.Degraded(
                        $"MT4 pump health degraded. Last update: {healthStatus.LastUpdate}, " +
                        $"Errors: {healthStatus.ErrorCount}"));
                }
                
                var data = new Dictionary<string, object>
                {
                    ["IsActive"] = healthStatus.IsActive,
                    ["LastUpdate"] = healthStatus.LastUpdate,
                    ["LastBidAskTime"] = healthStatus.LastBidAskTime?.ToString() ?? "Never",
                    ["UpdateCount"] = healthStatus.UpdateCount,
                    ["ErrorCount"] = healthStatus.ErrorCount
                };
                
                return Task.FromResult(HealthCheckResult.Healthy(
                    "MT4 pump is healthy", data));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking MT4 health");
                return Task.FromResult(HealthCheckResult.Unhealthy(
                    "Error checking MT4 health", ex));
            }
        }
    }
}
#endif

