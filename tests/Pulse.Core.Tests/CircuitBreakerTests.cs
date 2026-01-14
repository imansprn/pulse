using System;
using System.Threading.Tasks;
using Xunit;
using Pulse.Core;

namespace Pulse.Core.Tests
{
    public class CircuitBreakerTests
    {
        [Fact]
        public void CircuitBreaker_InitialState_IsClosed()
        {
            var circuitBreaker = new CircuitBreaker(5, TimeSpan.FromMinutes(1));
            Assert.Equal(CircuitState.Closed, circuitBreaker.State);
        }
        
        [Fact]
        public async Task CircuitBreaker_AfterThresholdFailures_Opens()
        {
            var circuitBreaker = new CircuitBreaker(3, TimeSpan.FromMinutes(1));
            
            // Simulate failures
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    await circuitBreaker.ExecuteAsync<bool>(() => throw new Exception("Test failure"));
                }
                catch { }
            }
            
            Assert.Equal(CircuitState.Open, circuitBreaker.State);
        }
        
        // Add more tests as needed
    }
}

