using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

using Pulse.Abstractions.Contracts.Services;
using Pulse.Abstractions.DTOs;

namespace Pulse.Services
{
    public class UserService : IUserService
    {
        private readonly ILogger<UserService> _logger;
        
        public UserService(ILogger<UserService> logger)
        {
            _logger = logger;
        }
        
        public Task PumpAsync(UserRequest request, string correlationId)
        {
            _logger.LogDebug("User pump for {AccountNo}. CorrelationId: {CorrelationId}", 
                request.AccountNo, correlationId);
            return Task.CompletedTask;
        }
    }
}

