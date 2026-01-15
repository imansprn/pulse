using System;
using Pulse.Abstractions.Models;
using MetaTrader4.Manager.Contracts;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Mappers
{
    /// <summary>
    /// Maps MetaTrader4.Manager.Contracts.TradeRecord to Pulse.Abstractions.Models.Trade
    /// </summary>
    public static class TradeMapper
    {
        /// <summary>
        /// Map TradeRecord to Trade
        /// </summary>
        public static Trade Map(TradeRecord? source)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            return new Trade
            {
                Order = source.Order,
                Login = source.Login,
                Symbol = source.Symbol ?? string.Empty,
                Digits = source.Digits,
                Cmd = (int)source.Cmd,
                Volume = source.Volume,
                OpenTime = DateTimeOffset.FromUnixTimeSeconds(source.OpenTime).DateTime,
                OpenPrice = source.OpenPrice,
                StopLoss = source.Sl,
                TakeProfit = source.Tp,
                CloseTime = source.CloseTime > 0 
                    ? DateTimeOffset.FromUnixTimeSeconds(source.CloseTime).DateTime 
                    : (DateTime?)null,
                ClosePrice = source.ClosePrice,
                Commission = source.Commission,
                CommissionAgent = source.CommissionAgent,
                Swap = source.Storage,
                Profit = source.Profit,
                Taxes = source.Taxes,
                Comment = source.Comment ?? string.Empty,
                Expiration = source.Expiration > 0 
                    ? DateTimeOffset.FromUnixTimeSeconds(source.Expiration).DateTime 
                    : (DateTime?)null,
                Reason = (int)source.Reason,
                GwVolume = source.GwVolume,
                GwOrder = source.GwOrder,
                GwOpenPrice = source.GwOpenPrice,
                GwClosePrice = source.GwClosePrice,
                MarginRate = source.MarginRate,
                State = (int)source.State,
                Magic = source.Magic,
                Activation = (int)source.Activation
            };
        }
    }
}
