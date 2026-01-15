using System;
using System.Threading;
using System.Threading.Tasks;
using Pulse.MT4Manager.Wrapper.Events;

namespace Pulse.MT4Manager.Wrapper.Contracts
{
    /// <summary>
    /// Interface for receiving MT4 pump events (real-time updates)
    /// </summary>
    public interface IMT4PumpReceiver : IDisposable
    {
        /// <summary>
        /// Gets whether pumping is currently active
        /// </summary>
        bool IsPumping { get; }

        /// <summary>
        /// Event raised when a quote is updated
        /// </summary>
        event EventHandler<QuoteUpdatedEventArgs>? QuoteUpdated;

        /// <summary>
        /// Event raised when a trade is updated (added, modified, or deleted)
        /// </summary>
        event EventHandler<TradeUpdatedEventArgs>? TradeUpdated;

        /// <summary>
        /// Event raised when a user is updated
        /// </summary>
        event EventHandler<UserUpdatedEventArgs>? UserUpdated;

        /// <summary>
        /// Event raised when a symbol is updated
        /// </summary>
        event EventHandler<SymbolUpdatedEventArgs>? SymbolUpdated;

        /// <summary>
        /// Event raised when a group is updated
        /// </summary>
        event EventHandler<GroupUpdatedEventArgs>? GroupUpdated;

        /// <summary>
        /// Event raised when pumping starts
        /// </summary>
        event EventHandler? PumpingStarted;

        /// <summary>
        /// Event raised when pumping stops
        /// </summary>
        event EventHandler? PumpingStopped;

        /// <summary>
        /// Start receiving pump events
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        Task StartPumpingAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Stop receiving pump events
        /// </summary>
        /// <param name="cancellationToken">Cancellation token</param>
        Task StopPumpingAsync(CancellationToken cancellationToken = default);
    }
}
