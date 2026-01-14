using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Pulse.MT4Api;
using Pulse.Abstractions.Models;
using Microsoft.Extensions.Logging;

namespace Pulse.MT4Api.Mock
{
    /// <summary>
    /// Mock implementation of MT4 Manager for Mac development
    /// Simulates MT4 pump events without requiring the native DLL
    /// </summary>
    public class MT4ManagerMock : IDisposable
    {
        private readonly ILogger<MT4ManagerMock> _logger;
        private Timer? _pumpTimer;
        private IPumpReceiver? _receiver;
        private bool _isConnected;
        private readonly Random _random = new();
        
        public MT4ManagerMock(ILogger<MT4ManagerMock> logger)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }
        
        public bool IsConnected => _isConnected;
        
        public Task<bool> ConnectAsync(string server, int account, string password)
        {
            _logger.LogInformation("Mock: Connecting to {Server} with account {Account}", server, account);
            _isConnected = true;
            return Task.FromResult(true);
        }
        
        public void StartPumping(IPumpReceiver receiver, int flags)
        {
            if (receiver == null)
                throw new ArgumentNullException(nameof(receiver));
            
            _receiver = receiver;
            _logger.LogInformation("Mock: Starting pump simulation");
            
            // Simulate pump start event
            receiver.OnPump(MT4Constants.PumpEvents.PUMP_START_PUMPING, 0, IntPtr.Zero, IntPtr.Zero);
            
            // Simulate pump events
            _pumpTimer = new Timer(_ =>
            {
                if (_receiver == null)
                    return;
                
                // Simulate BIDASK updates every 100ms
                _receiver.OnPump(MT4Constants.PumpEvents.PUMP_UPDATE_BIDASK, 0, IntPtr.Zero, IntPtr.Zero);
                
                // Simulate trade updates occasionally
                if (_random.Next(100) < 5)
                {
                    _receiver.OnPump(MT4Constants.PumpEvents.PUMP_UPDATE_TRADES, 
                        MT4Constants.TransactionTypes.TRANS_ADD, IntPtr.Zero, IntPtr.Zero);
                }
                
                // Simulate user updates rarely
                if (_random.Next(1000) < 2)
                {
                    _receiver.OnPump(MT4Constants.PumpEvents.PUMP_UPDATE_USERS, 0, IntPtr.Zero, IntPtr.Zero);
                }
            }, null, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100));
        }
        
        public void StopPumping()
        {
            if (_receiver != null)
            {
                _receiver.OnPump(MT4Constants.PumpEvents.PUMP_STOP_PUMPING, 0, IntPtr.Zero, IntPtr.Zero);
            }
            
            _pumpTimer?.Dispose();
            _pumpTimer = null;
            _logger.LogInformation("Mock: Pump simulation stopped");
        }
        
        public Task<bool> PingAsync()
        {
            return Task.FromResult(_isConnected);
        }
        
        public Task<Quote[]> GetSymbolInfoUpdatedAsync(int maxSymbols)
        {
            // Return mock symbol data
            var quotes = new List<Quote>();
            var symbols = new[] { "EURUSD", "GBPUSD", "USDJPY", "AUDUSD", "USDCAD" };
            
            foreach (var symbol in symbols.Take(maxSymbols))
            {
                quotes.Add(new Quote
                {
                    Symbol = symbol,
                    Digits = 5,
                    Bid = 1.0 + (_random.NextDouble() * 0.5),
                    Ask = 1.0 + (_random.NextDouble() * 0.5) + 0.0002,
                    LastTime = DateTime.UtcNow,
                    Point = 0.00001,
                    Spread = 2,
                    High = 1.1,
                    Low = 0.9,
                    Commission = 0.0,
                    CommissionType = 0
                });
            }
            
            return Task.FromResult(quotes.ToArray());
        }
        
        public Task<Trade[]> GetTradesAsync()
        {
            return Task.FromResult(Array.Empty<Trade>());
        }
        
        public Task<User[]> GetUsersAsync()
        {
            return Task.FromResult(Array.Empty<User>());
        }
        
        public Task<OnlineUser[]> GetOnlineUsersAsync()
        {
            return Task.FromResult(Array.Empty<OnlineUser>());
        }
        
        public Task<Group[]> GetGroupsAsync()
        {
            return Task.FromResult(Array.Empty<Group>());
        }
        
        public Task<Symbol[]> GetSymbolsAsync()
        {
            return Task.FromResult(Array.Empty<Symbol>());
        }
        
        public void Dispose()
        {
            StopPumping();
            _pumpTimer?.Dispose();
        }
    }
}

