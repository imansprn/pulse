using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Pulse.Abstractions.Contracts.Data;

namespace Pulse.Core.Health
{
    public class HealthCheckRegistry : IHealthCheckRegistry
    {
        private readonly Dictionary<string, Func<Task<bool>>> _checks = new();
        private readonly object _lock = new();
        
        public void Register(string name, Func<Task<bool>> check)
        {
            lock (_lock)
            {
                _checks[name] = check;
            }
        }
        
        public async Task<bool> CheckHealthAsync(string name)
        {
            Func<Task<bool>>? check;
            lock (_lock)
            {
                _checks.TryGetValue(name, out check);
            }
            
            if (check == null)
                return false;
            
            try
            {
                return await check();
            }
            catch
            {
                return false;
            }
        }
    }
}

