using System;
using System.Collections.Generic;
using System.Linq;
using Pulse.Abstractions.Configuration;

namespace Pulse.Core.Configuration
{
    /// <summary>
    /// Validates configuration on application startup
    /// </summary>
    public static class ConfigurationValidator
    {
        public static List<string> ValidateConnectionConfig(ConnectionConfig config)
        {
            var errors = new List<string>();
            
            if (config.MaxConnections < 1)
                errors.Add("MaxConnections must be at least 1");
            
            if (config.MaxConnections > 10)
                errors.Add("MaxConnections should not exceed 10 (MT4 server limitation)");
            
            if (config.HealthCheckInterval < TimeSpan.FromSeconds(1))
                errors.Add("HealthCheckInterval must be at least 1 second");
            
            if (config.HealthCheckInterval > TimeSpan.FromMinutes(5))
                errors.Add("HealthCheckInterval should not exceed 5 minutes");
            
            if (config.ReconnectDelay < TimeSpan.FromSeconds(1))
                errors.Add("ReconnectDelay must be at least 1 second");
            
            if (config.MaxReconnectAttempts < 1)
                errors.Add("MaxReconnectAttempts must be at least 1");
            
            if (config.ConnectionTimeout < TimeSpan.FromSeconds(5))
                errors.Add("ConnectionTimeout must be at least 5 seconds");
            
            if (config.CircuitBreakerEnabled)
            {
                if (config.CircuitBreakerThreshold < 1)
                    errors.Add("CircuitBreakerThreshold must be at least 1");
                
                if (config.CircuitBreakerTimeout < TimeSpan.FromSeconds(10))
                    errors.Add("CircuitBreakerTimeout must be at least 10 seconds");
            }
            
            if (config.RateLimitEnabled)
            {
                if (config.MaxRequestsPerMinute < 1)
                    errors.Add("MaxRequestsPerMinute must be at least 1");
                
                if (config.BurstSize < 1)
                    errors.Add("BurstSize must be at least 1");
            }
            
            return errors;
        }
        
        public static List<string> ValidatePumpingConfig(PumpingConfig config)
        {
            var errors = new List<string>();
            
            if (config.BidAskMinInterval < 100)
                errors.Add("BidAskMinInterval should be at least 100ms");
            
            if (config.BidAskMinInterval > 5000)
                errors.Add("BidAskMinInterval should not exceed 5000ms (5 seconds)");
            
            if (config.WorkerCount < 1)
                errors.Add("WorkerCount must be at least 1");
            
            if (config.WorkerCount > Environment.ProcessorCount * 2)
                errors.Add($"WorkerCount should not exceed {Environment.ProcessorCount * 2} (2x CPU cores)");
            
            return errors;
        }
        
        public static void ThrowIfInvalid(ConnectionConfig connectionConfig, PumpingConfig pumpingConfig)
        {
            var allErrors = new List<string>();
            
            allErrors.AddRange(ValidateConnectionConfig(connectionConfig));
            allErrors.AddRange(ValidatePumpingConfig(pumpingConfig));
            
            if (allErrors.Any())
            {
                throw new InvalidOperationException(
                    "Configuration validation failed:\n" + string.Join("\n", allErrors));
            }
        }
    }
}

