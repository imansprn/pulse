using System;

namespace Pulse.Core.Health
{
    /// <summary>
    /// Health status of the pump system
    /// </summary>
    public class PumpHealthStatus
    {
        public bool IsActive { get; set; }
        public DateTime LastUpdate { get; set; }
        public DateTime? LastBidAskTime { get; set; }
        public long UpdateCount { get; set; }
        public long ErrorCount { get; set; }
        
        /// <summary>
        /// Check if pump is healthy
        /// </summary>
        public bool IsHealthy()
        {
            if (!IsActive)
                return false;
            
            // Consider unhealthy if no update in last 30 seconds
            if (LastBidAskTime.HasValue)
            {
                var timeSinceLastUpdate = DateTime.UtcNow - LastBidAskTime.Value;
                if (timeSinceLastUpdate > TimeSpan.FromSeconds(30))
                    return false;
            }
            
            // Consider unhealthy if too many errors
            if (ErrorCount > 100)
                return false;
            
            return true;
        }
        
        public PumpHealthStatus Clone()
        {
            return new PumpHealthStatus
            {
                IsActive = IsActive,
                LastUpdate = LastUpdate,
                LastBidAskTime = LastBidAskTime,
                UpdateCount = UpdateCount,
                ErrorCount = ErrorCount
            };
        }
    }
}

