using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

using Pulse.Abstractions.Contracts.Services;

namespace Pulse.Services
{
    public class AuthService : IAuthService
    {
        private readonly ILogger<AuthService> _logger;
        
        public AuthService(ILogger<AuthService> logger)
        {
            _logger = logger;
        }
        
        public Task ClearMtApiAsync(string correlationId)
        {
            _logger.LogDebug("Clearing MT API. CorrelationId: {CorrelationId}", correlationId);
            return Task.CompletedTask;
        }
    }
}

