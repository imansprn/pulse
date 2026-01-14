using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

using Pulse.Abstractions.Contracts.Services;

namespace Pulse.Services
{
    public class AccountProfitService : IAccountProfitService
    {
        private readonly ILogger<AccountProfitService> _logger;
        
        public AccountProfitService(ILogger<AccountProfitService> logger)
        {
            _logger = logger;
        }
        
        public Task PumpAsync(List<object> accounts, string correlationId)
        {
            _logger.LogDebug("Account profit pump for {Count} accounts. CorrelationId: {CorrelationId}", 
                accounts?.Count ?? 0, correlationId);
            return Task.CompletedTask;
        }
    }
}

