using System;
using Pulse.Abstractions.Models;
using MetaTrader4.Manager.Contracts.Configuration;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Mappers
{
    /// <summary>
    /// Maps MetaTrader4.Manager.Contracts.Configuration.Symbol to Pulse.Abstractions.Models.Symbol
    /// </summary>
    public static class SymbolMapper
    {
        /// <summary>
        /// Map Configuration.Symbol to Symbol
        /// </summary>
        public static Symbol Map(Symbol? source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            return new Symbol
            {
                Name = source.Name ?? string.Empty,
                Digits = source.Digits,
                Point = source.Point,
                Spread = source.Spread,
                Commission = source.Commission,
                CommissionType = (int)source.CommissionType,
                Count = source.Count,
                High = source.High,
                Low = source.Low,
                SpreadBalance = source.SpreadBalance,
                UpdateFlag = source.UpdateFlag,
                Visible = source.Visible != 0,
                Type = source.Type,
                Realtime = source.Realtime != 0
            };
        }
    }
}
