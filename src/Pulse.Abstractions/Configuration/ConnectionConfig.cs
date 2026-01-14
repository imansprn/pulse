using System;

namespace Pulse.Abstractions.Configuration
{
    /// <summary>
    /// Configuration for MT4 connection management
    /// </summary>
    public class ConnectionConfig
    {
        public int MaxConnections { get; set; } = 3;
        public TimeSpan HealthCheckInterval { get; set; } = TimeSpan.FromSeconds(10);
        public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(5);
        public int MaxReconnectAttempts { get; set; } = 3;
        public TimeSpan ConnectionTimeout { get; set; } = TimeSpan.FromSeconds(30);
        
        // Circuit breaker
        public bool CircuitBreakerEnabled { get; set; } = true;
        public int CircuitBreakerThreshold { get; set; } = 5;
        public TimeSpan CircuitBreakerTimeout { get; set; } = TimeSpan.FromMinutes(1);
        
        // Rate limiting
        public bool RateLimitEnabled { get; set; } = true;
        public int MaxRequestsPerMinute { get; set; } = 60;
        public int BurstSize { get; set; } = 10;
        public TimeSpan RateLimitWindow { get; set; } = TimeSpan.FromMinutes(1);
    }
}

