using System;

namespace Pulse.MT4Manager.Wrapper.Configuration
{
    /// <summary>
    /// Configuration options for MT4 Manager Wrapper
    /// </summary>
    public class MT4WrapperOptions
    {
        /// <summary>
        /// Connection pool size (default: 3)
        /// </summary>
        public int ConnectionPoolSize { get; set; } = 3;

        /// <summary>
        /// Connection timeout (default: 30 seconds)
        /// </summary>
        public TimeSpan ConnectionTimeout { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Health check interval (default: 10 seconds)
        /// </summary>
        public TimeSpan HealthCheckInterval { get; set; } = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Reconnect delay when connection is lost (default: 5 seconds)
        /// </summary>
        public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Maximum number of reconnect attempts (default: 3)
        /// </summary>
        public int MaxReconnectAttempts { get; set; } = 3;

        /// <summary>
        /// Enable circuit breaker pattern (default: true)
        /// </summary>
        public bool CircuitBreakerEnabled { get; set; } = true;

        /// <summary>
        /// Circuit breaker failure threshold (default: 5)
        /// </summary>
        public int CircuitBreakerThreshold { get; set; } = 5;

        /// <summary>
        /// Circuit breaker timeout (default: 1 minute)
        /// </summary>
        public TimeSpan CircuitBreakerTimeout { get; set; } = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Enable rate limiting (default: true)
        /// </summary>
        public bool RateLimitEnabled { get; set; } = true;

        /// <summary>
        /// Maximum requests per minute (default: 60)
        /// </summary>
        public int MaxRequestsPerMinute { get; set; } = 60;

        /// <summary>
        /// Rate limit window (default: 1 minute)
        /// </summary>
        public TimeSpan RateLimitWindow { get; set; } = TimeSpan.FromMinutes(1);
    }
}
