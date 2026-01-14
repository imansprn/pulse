using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Pulse.Core
{
    /// <summary>
    /// Circuit breaker pattern implementation for fault tolerance
    /// Prevents cascading failures by opening circuit after threshold failures
    /// </summary>
    public class CircuitBreaker
    {
        private int _failureCount = 0;
        private DateTime? _lastFailureTime = null;
        private CircuitState _state = CircuitState.Closed;
        private readonly object _lock = new();
        private readonly int _threshold;
        private readonly TimeSpan _timeout;
        private readonly ILogger<CircuitBreaker>? _logger;
        
        public CircuitBreaker(int threshold, TimeSpan timeout, ILogger<CircuitBreaker>? logger = null)
        {
            _threshold = threshold;
            _timeout = timeout;
            _logger = logger;
        }
        
        public CircuitState State
        {
            get
            {
                lock (_lock)
                {
                    if (_state == CircuitState.Open && 
                        _lastFailureTime.HasValue &&
                        DateTime.UtcNow - _lastFailureTime.Value > _timeout)
                    {
                        _state = CircuitState.HalfOpen;
                        _logger?.LogInformation("Circuit breaker moving to HalfOpen state");
                    }
                    return _state;
                }
            }
        }
        
        public async Task<T> ExecuteAsync<T>(Func<Task<T>> operation)
        {
            if (State == CircuitState.Open)
            {
                throw new CircuitBreakerOpenException(
                    $"Circuit breaker is open. Last failure: {_lastFailureTime}");
            }
        
            try
            {
                var result = await operation();
                OnSuccess();
                return result;
            }
            catch (Exception ex)
            {
                OnFailure();
                throw;
            }
        }
        
        private void OnSuccess()
        {
            lock (_lock)
            {
                if (_state == CircuitState.HalfOpen)
                {
                    _state = CircuitState.Closed;
                    _failureCount = 0;
                    _logger?.LogInformation("Circuit breaker closed after successful operation");
                }
            }
        }
        
        private void OnFailure()
        {
            lock (_lock)
            {
                _failureCount++;
                _lastFailureTime = DateTime.UtcNow;
                
                if (_failureCount >= _threshold)
                {
                    _state = CircuitState.Open;
                    _logger?.LogWarning(
                        "Circuit breaker opened after {Count} failures",
                        _failureCount);
                }
            }
        }
        
        public void Reset()
        {
            lock (_lock)
            {
                _state = CircuitState.Closed;
                _failureCount = 0;
                _lastFailureTime = null;
                _logger?.LogInformation("Circuit breaker manually reset");
            }
        }
    }
    
    public enum CircuitState
    {
        Closed,
        Open,
        HalfOpen
    }
    
    public class CircuitBreakerOpenException : Exception
    {
        public CircuitBreakerOpenException(string message) : base(message) { }
    }
}

