using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace Pulse.MT4Api
{
    /// <summary>
    /// Bridge between MT4's unmanaged callback and managed C# code
    /// Uses static callback pattern to prevent garbage collection
    /// </summary>
    public class PumpReceiverBridge
    {
        private static IPumpReceiver? _globalReceiver;
        private static readonly object _receiverLock = new();
        private static ILogger<PumpReceiverBridge>? _logger;
        
        // Performance metrics
        private static long _callbackCount = 0;
        private static long _totalCallbackTime = 0;
        private static DateTime _lastCallbackTime = DateTime.MinValue;
        private static long _errorCount = 0;
        
        /// <summary>
        /// Initialize logger (call once at startup)
        /// </summary>
        public static void Initialize(ILogger<PumpReceiverBridge> logger)
        {
            _logger = logger;
        }
        
        /// <summary>
        /// Static callback that MT4 DLL will invoke
        /// MUST be static and kept alive to prevent GC
        /// </summary>
#if WINDOWS
        [MonoPInvokeCallback(typeof(MT4ManagerAPI.PumpCallback))]
        public static void OnPumpCallback(int code, int typ, IntPtr data, IntPtr param)
#else
        public static void OnPumpCallback(int code, int typ, IntPtr data, IntPtr param)
#endif
        {
            var startTime = Stopwatch.GetTimestamp();
            _lastCallbackTime = DateTime.UtcNow;
            
            try
            {
                Interlocked.Increment(ref _callbackCount);
                
                // Get receiver in thread-safe manner
                IPumpReceiver? receiver;
                lock (_receiverLock)
                {
                    receiver = _globalReceiver;
                }
                
                if (receiver != null)
                {
                    receiver.OnPump(code, typ, data, param);
                }
                else
                {
                    _logger?.LogWarning(
                        "Pump callback received but no receiver registered. Code: {Code}",
                        code);
                }
            }
            catch (Exception ex)
            {
                // Critical: Never let exceptions escape to unmanaged code
                Interlocked.Increment(ref _errorCount);
                _logger?.LogError(ex,
                    "Exception in pump callback. Code: {Code}, Type: {Type}, ErrorCount: {ErrorCount}",
                    code, typ, _errorCount);
            }
            finally
            {
                var elapsed = Stopwatch.GetElapsedTime(startTime);
                var elapsedTicks = elapsed.Ticks;
                Interlocked.Add(ref _totalCallbackTime, elapsedTicks);
            }
        }
        
        /// <summary>
        /// Register global pump receiver
        /// Thread-safe singleton pattern
        /// </summary>
        public static void SetGlobalReceiver(IPumpReceiver receiver)
        {
            if (receiver == null)
                throw new ArgumentNullException(nameof(receiver));
            
            lock (_receiverLock)
            {
                if (_globalReceiver != null)
                {
                    _logger?.LogWarning("Replacing existing pump receiver");
                }
                _globalReceiver = receiver;
                _logger?.LogInformation("Pump receiver registered: {Type}",
                    receiver.GetType().Name);
            }
        }
        
        /// <summary>
        /// Unregister global pump receiver
        /// </summary>
        public static void ClearGlobalReceiver()
        {
            lock (_receiverLock)
            {
                _globalReceiver = null;
                _logger?.LogInformation("Pump receiver cleared");
            }
        }
        
        /// <summary>
        /// Get callback delegate - must be kept alive
        /// Store as instance field to prevent GC
        /// </summary>
#if WINDOWS
        public static MT4ManagerAPI.PumpCallback GetCallback()
        {
            return OnPumpCallback;
        }
#else
        public static Action<int, int, IntPtr, IntPtr> GetCallback()
        {
            return OnPumpCallback;
        }
#endif
        
        /// <summary>
        /// Get callback performance metrics
        /// </summary>
        public static PumpCallbackMetrics GetMetrics()
        {
            var count = Interlocked.Read(ref _callbackCount);
            var totalTime = Interlocked.Read(ref _totalCallbackTime);
            var errors = Interlocked.Read(ref _errorCount);
            var avgTime = count > 0 ? totalTime / count : 0;
            
            return new PumpCallbackMetrics
            {
                TotalCallbacks = count,
                AverageCallbackTimeMs = avgTime / (Stopwatch.Frequency / 1000.0),
                LastCallbackTime = _lastCallbackTime,
                ErrorCount = errors,
                ErrorRate = count > 0 ? (double)errors / count : 0
            };
        }
        
        /// <summary>
        /// Reset metrics (for testing)
        /// </summary>
        public static void ResetMetrics()
        {
            Interlocked.Exchange(ref _callbackCount, 0);
            Interlocked.Exchange(ref _totalCallbackTime, 0);
            Interlocked.Exchange(ref _errorCount, 0);
            _lastCallbackTime = DateTime.MinValue;
        }
    }
    
    public class PumpCallbackMetrics
    {
        public long TotalCallbacks { get; set; }
        public double AverageCallbackTimeMs { get; set; }
        public DateTime LastCallbackTime { get; set; }
        public long ErrorCount { get; set; }
        public double ErrorRate { get; set; }
    }
}

