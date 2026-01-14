using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

using Pulse.Abstractions.Contracts.Services;
using Pulse.Abstractions.DTOs;

namespace Pulse.Services
{
    public class AccountService : IAccountService
    {
        private readonly ILogger<AccountService> _logger;
        
        public AccountService(ILogger<AccountService> logger)
        {
            _logger = logger;
        }
        
        public Task<List<object>> GetOnlineAccountsAsync()
        {
            _logger.LogDebug("Getting online accounts");
            return Task.FromResult(new List<object>());
        }
        
        public Task PumpAsync(AccountRequest request, string correlationId)
        {
            _logger.LogDebug("Account pump for {AccountNo}. CorrelationId: {CorrelationId}", 
                request.AccountNo, correlationId);
            return Task.CompletedTask;
        }
    }
}

