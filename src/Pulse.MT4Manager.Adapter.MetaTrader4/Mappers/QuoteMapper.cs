using System;
using Pulse.Abstractions.Models;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Mappers
{
    /// <summary>
    /// Maps MetaTrader4.Manager.Contracts.SymbolInfo to Pulse.Abstractions.Models.Quote
    /// </summary>
    public static class QuoteMapper
    {
        /// <summary>
        /// Map SymbolInfo to Quote
        /// </summary>
        public static Quote Map(SymbolInfo? source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            return new Quote
            {
                Symbol = source.Symbol ?? string.Empty,
                Digits = source.Digits,
                Bid = source.Bid,
                Ask = source.Ask,
                LastTime = DateTimeOffset.FromUnixTimeSeconds(source.LastTime).DateTime,
                Point = source.Point,
                Spread = source.Spread,
                High = source.High,
                Low = source.Low,
                Commission = source.Commission,
                CommissionType = source.CommType
            };
        }
    }
}
