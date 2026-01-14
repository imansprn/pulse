using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Pulse.Core.Telemetry
{
    /// <summary>
    /// Centralized telemetry for Pulse system
    /// </summary>
    public static class PulseTelemetry
    {
        public const string ServiceName = "Pulse.MT4";
        public const string ServiceVersion = "1.0.0";
        
        // ActivitySource for distributed tracing
        public static readonly ActivitySource ActivitySource = new(ServiceName, ServiceVersion);
        
        // Meter for metrics
        public static readonly Meter Meter = new(ServiceName, ServiceVersion);
        
        // Counters
        public static readonly Counter<long> PumpCallbacksTotal = 
            Meter.CreateCounter<long>("pulse.pump.callbacks.total", "callbacks", "Total pump callbacks received");
        
        public static readonly Counter<long> PumpEventsProcessed = 
            Meter.CreateCounter<long>("pulse.pump.events.processed", "events", "Total pump events processed");
        
        public static readonly Counter<long> PumpEventsDropped = 
            Meter.CreateCounter<long>("pulse.pump.events.dropped", "events", "Total pump events dropped");
        
        public static readonly Counter<long> QuotesProcessed = 
            Meter.CreateCounter<long>("pulse.quotes.processed", "quotes", "Total quotes processed");
        
        public static readonly Counter<long> TradesProcessed = 
            Meter.CreateCounter<long>("pulse.trades.processed", "trades", "Total trades processed");
        
        // Histograms
        public static readonly Histogram<double> CallbackLatency = 
            Meter.CreateHistogram<double>("pulse.pump.callback.latency", "ms", "Pump callback latency");
        
        public static readonly Histogram<double> EventProcessingLatency = 
            Meter.CreateHistogram<double>("pulse.event.processing.latency", "ms", "Event processing latency");
        
        public static readonly Histogram<double> QuoteProcessingLatency = 
            Meter.CreateHistogram<double>("pulse.quote.processing.latency", "ms", "Quote processing latency");
        
        // Observable Gauges
        public static readonly ObservableGauge<int> ActiveConnections = 
            Meter.CreateObservableGauge<int>("pulse.connections.active", 
                () => GetActiveConnectionCount(), "connections", "Active MT4 connections");
        
        public static readonly ObservableGauge<int> QueueDepth = 
            Meter.CreateObservableGauge<int>("pulse.queue.depth", 
                () => GetQueueDepth(), "events", "Event queue depth");
        
        private static Func<int> GetActiveConnectionCount = () => 0;
        private static Func<int> GetQueueDepth = () => 0;
        
        public static void RegisterActiveConnectionsProvider(Func<int> provider)
        {
            GetActiveConnectionCount = provider;
        }
        
        public static void RegisterQueueDepthProvider(Func<int> provider)
        {
            GetQueueDepth = provider;
        }
    }
}

