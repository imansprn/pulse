using System;

namespace Pulse.MT4Api
{
    /// <summary>
    /// Interface for receiving MT4 pump events
    /// NOTE: This is kept only for MT4ManagerMock compatibility.
    /// New code should use Pulse.MT4Manager.Wrapper.Contracts.IMT4PumpReceiver instead.
    /// </summary>
    [Obsolete("Use Pulse.MT4Manager.Wrapper.Contracts.IMT4PumpReceiver instead. This interface is kept only for MT4ManagerMock compatibility.")]
    public interface IPumpReceiver
    {
        /// <summary>
        /// Called when MT4 sends a pump event
        /// </summary>
        /// <param name="code">Pump event code (PUMP_UPDATE_BIDASK, etc.)</param>
        /// <param name="typ">Transaction type (TRANS_ADD, TRANS_UPDATE, TRANS_DELETE)</param>
        /// <param name="data">Pointer to event data (TradeRecord, SymbolInfo, etc.)</param>
        /// <param name="param">Additional parameter</param>
        void OnPump(int code, int typ, IntPtr data, IntPtr param);
    }
}
