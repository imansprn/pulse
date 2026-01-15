using System;
using Pulse.Abstractions.Models;

namespace Pulse.MT4Manager.Wrapper.Events
{
    /// <summary>
    /// Event arguments for trade update events
    /// </summary>
    public class TradeUpdatedEventArgs : EventArgs
    {
        /// <summary>
        /// The updated trade
        /// </summary>
        public Trade Trade { get; }

        /// <summary>
        /// The type of change (Add, Update, Delete)
        /// </summary>
        public TradeChangeType ChangeType { get; }

        /// <summary>
        /// Initializes a new instance of TradeUpdatedEventArgs
        /// </summary>
        /// <param name="trade">The updated trade</param>
        /// <param name="changeType">The type of change</param>
        public TradeUpdatedEventArgs(Trade trade, TradeChangeType changeType)
        {
            Trade = trade ?? throw new ArgumentNullException(nameof(trade));
            ChangeType = changeType;
        }
    }
}
