using System;
using Pulse.Abstractions.Models;

namespace Pulse.MT4Manager.Wrapper.Events
{
    /// <summary>
    /// Event arguments for symbol update events
    /// </summary>
    public class SymbolUpdatedEventArgs : EventArgs
    {
        /// <summary>
        /// The updated symbol
        /// </summary>
        public Symbol Symbol { get; }

        /// <summary>
        /// Initializes a new instance of SymbolUpdatedEventArgs
        /// </summary>
        /// <param name="symbol">The updated symbol</param>
        public SymbolUpdatedEventArgs(Symbol symbol)
        {
            Symbol = symbol ?? throw new ArgumentNullException(nameof(symbol));
        }
    }
}
