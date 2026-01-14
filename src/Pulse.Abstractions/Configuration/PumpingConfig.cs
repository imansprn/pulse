namespace Pulse.Abstractions.Configuration
{
    /// <summary>
    /// Configuration for pump event processing
    /// </summary>
    public class PumpingConfig
    {
        public PumpingFeatureConfig UpdateBidAsk { get; set; } = new();
        public PumpingFeatureConfig UpdateTrades { get; set; } = new();
        public PumpingFeatureConfig UpdateUsers { get; set; } = new();
        public PumpingFeatureConfig UpdateGroups { get; set; } = new();
        public PumpingFeatureConfig UpdateSymbols { get; set; } = new();
        public PumpingFeatureConfig UpdateOnline { get; set; } = new();
        
        public long BidAskMinInterval { get; set; } = 500; // milliseconds
        public int WorkerCount { get; set; } = 4;
        
        public WorkerConfig Worker { get; set; } = new();
    }
    
    public class PumpingFeatureConfig
    {
        public bool IsEnabled { get; set; } = true;
    }
    
    public class WorkerConfig
    {
        public WorkerFeatureConfig Chart { get; set; } = new();
        public WorkerFeatureConfig Quote { get; set; } = new();
        public WorkerFeatureConfig AccountProfit { get; set; } = new();
        public WorkerFeatureConfig TradeProfit { get; set; } = new();
    }
    
    public class WorkerFeatureConfig
    {
        public bool IsEnabled { get; set; } = true;
    }
}

