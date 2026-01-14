using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Contracts.Services;
using Pulse.Abstractions.Models;

namespace Pulse.Services
{
    public class GroupService : IGroupService
    {
        private readonly ILogger<GroupService> _logger;
        
        public GroupService(ILogger<GroupService> logger)
        {
            _logger = logger;
        }
        
        public Task SendGroupAsync(Group group, string correlationId)
        {
            _logger.LogDebug("Sending group {Name}. CorrelationId: {CorrelationId}", 
                group.Name, correlationId);
            return Task.CompletedTask;
        }
    }
}

