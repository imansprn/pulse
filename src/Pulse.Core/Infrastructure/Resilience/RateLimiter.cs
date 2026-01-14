using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Pulse.Core
{
    /// <summary>
    /// Rate limiter to protect MT4 server from overload
    /// Implements sliding window rate limiting
    /// </summary>
    public class RateLimiter : IDisposable
    {
        private readonly int _maxRequests;
        private readonly TimeSpan _window;
        private readonly Queue<DateTime> _requestTimes = new();
        private readonly object _lock = new();
        private readonly Timer _cleanupTimer;
        private readonly ILogger<RateLimiter>? _logger;
        
        public RateLimiter(int maxRequests, TimeSpan window, ILogger<RateLimiter>? logger = null)
        {
            _maxRequests = maxRequests;
            _window = window;
            _logger = logger;
            _cleanupTimer = new Timer(Cleanup, null, window / 2, window / 2);
        }
        
        public bool Allow()
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                var cutoff = now - _window;
                
                // Remove old requests
                while (_requestTimes.Count > 0 && _requestTimes.Peek() < cutoff)
                {
                    _requestTimes.Dequeue();
                }
                
                if (_requestTimes.Count >= _maxRequests)
                {
                    _logger?.LogDebug(
                        "Rate limit exceeded: {Count}/{Max} requests in window",
                        _requestTimes.Count, _maxRequests);
                    return false;
                }
                
                _requestTimes.Enqueue(now);
                return true;
            }
        }
        
        public async Task WaitAsync(CancellationToken cancellationToken = default)
        {
            while (!Allow())
            {
                await Task.Delay(100, cancellationToken);
            }
        }
        
        private void Cleanup(object? state)
        {
            lock (_lock)
            {
                var now = DateTime.UtcNow;
                var cutoff = now - _window;
                
                while (_requestTimes.Count > 0 && _requestTimes.Peek() < cutoff)
                {
                    _requestTimes.Dequeue();
                }
            }
        }
        
        public RateLimiterStats GetStats()
        {
            lock (_lock)
            {
                return new RateLimiterStats
                {
                    CurrentRequests = _requestTimes.Count,
                    MaxRequests = _maxRequests,
                    Window = _window,
                    AvailableRequests = Math.Max(0, _maxRequests - _requestTimes.Count)
                };
            }
        }
        
        public void Dispose()
        {
            _cleanupTimer?.Dispose();
        }
    }
    
    public class RateLimiterStats
    {
        public int CurrentRequests { get; set; }
        public int MaxRequests { get; set; }
        public int AvailableRequests { get; set; }
        public TimeSpan Window { get; set; }
    }
}

