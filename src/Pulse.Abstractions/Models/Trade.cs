using System;

namespace Pulse.Abstractions.Models
{
    /// <summary>
    /// Represents a trade/order
    /// </summary>
    public class Trade
    {
        public int Order { get; set; }
        public int Login { get; set; }
        public string Symbol { get; set; } = string.Empty;
        public int Digits { get; set; }
        public int Cmd { get; set; }
        public int Volume { get; set; }
        public DateTime OpenTime { get; set; }
        public double OpenPrice { get; set; }
        public double StopLoss { get; set; }
        public double TakeProfit { get; set; }
        public DateTime? CloseTime { get; set; }
        public double ClosePrice { get; set; }
        public double Commission { get; set; }
        public double CommissionAgent { get; set; }
        public double Swap { get; set; }
        public double Profit { get; set; }
        public double Taxes { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime? Expiration { get; set; }
        public int Reason { get; set; }
        public int GwVolume { get; set; }
        public int GwOrder { get; set; }
        public int GwOpenPrice { get; set; }
        public int GwClosePrice { get; set; }
        public double MarginRate { get; set; }
        public int State { get; set; }
        public int Magic { get; set; }
        public int Activation { get; set; }
        
        // Trade state constants (moved from MT4Constants to avoid dependency)
        private const int TS_OPENED = 0;
        private const int TS_CLOSED = 1;
        private const int TS_DELETED = 2;
        
        /// <summary>
        /// Check if trade is open
        /// </summary>
        public bool IsOpen => State == TS_OPENED;
        
        /// <summary>
        /// Check if trade is closed
        /// </summary>
        public bool IsClosed => State == TS_CLOSED;
        
        /// <summary>
        /// Check if trade is deleted
        /// </summary>
        public bool IsDeleted => State == TS_DELETED;
    }
    
    /// <summary>
    /// Trade change type
    /// </summary>
    public enum TradeChangeType
    {
        Add = 0,
        Update = 1,
        Delete = 2
    }
}

