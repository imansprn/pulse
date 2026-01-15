using System;
using Pulse.Abstractions.Models;

namespace Pulse.MT4Manager.Wrapper.Events
{
    /// <summary>
    /// Event arguments for quote update events
    /// </summary>
    public class QuoteUpdatedEventArgs : EventArgs
    {
        /// <summary>
        /// The updated quote
        /// </summary>
        public Quote Quote { get; }

        /// <summary>
        /// Initializes a new instance of QuoteUpdatedEventArgs
        /// </summary>
        /// <param name="quote">The updated quote</param>
        public QuoteUpdatedEventArgs(Quote quote)
        {
            Quote = quote ?? throw new ArgumentNullException(nameof(quote));
        }
    }
}
