using System;

namespace Pulse.Abstractions.Contracts.Events
{
    public class PumpEvent
    {
        public int Code { get; set; }
        public int Type { get; set; }
        public IntPtr Data { get; set; }
        public IntPtr Param { get; set; }
        public DateTime Timestamp { get; set; }
        public string CorrelationId { get; set; } = string.Empty;
    }
}

