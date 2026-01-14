using System;

namespace Pulse.Abstractions.Models
{
    /// <summary>
    /// Represents a real-time quote (bid/ask) for a trading symbol
    /// </summary>
    public class Quote
    {
        public string Symbol { get; set; } = string.Empty;
        public int Digits { get; set; }
        public double Bid { get; set; }
        public double Ask { get; set; }
        public DateTime LastTime { get; set; }
        public double Point { get; set; }
        public int Spread { get; set; }
        public double High { get; set; }
        public double Low { get; set; }
        public double Commission { get; set; }
        public int CommissionType { get; set; }
        
        /// <summary>
        /// Calculate spread in points
        /// </summary>
        public double SpreadInPoints => Point > 0 ? (Ask - Bid) / Point : 0;
        
        /// <summary>
        /// Calculate mid price
        /// </summary>
        public double MidPrice => (Bid + Ask) / 2.0;
    }
}

