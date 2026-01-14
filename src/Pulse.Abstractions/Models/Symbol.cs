namespace Pulse.Abstractions.Models
{
    /// <summary>
    /// Represents a trading symbol
    /// </summary>
    public class Symbol
    {
        public string Name { get; set; } = string.Empty;
        public int Digits { get; set; }
        public double Point { get; set; }
        public int Spread { get; set; }
        public double Commission { get; set; }
        public int CommissionType { get; set; }
        public int Count { get; set; }
        public double High { get; set; }
        public double Low { get; set; }
        public int SpreadBalance { get; set; }
        public int UpdateFlag { get; set; }
        public bool Visible { get; set; }
        public int Type { get; set; }
        public bool Realtime { get; set; }
    }
}

