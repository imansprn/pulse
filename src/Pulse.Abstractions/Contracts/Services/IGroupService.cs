using System.Threading.Tasks;
using Pulse.Abstractions.Models;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface IGroupService
    {
        Task SendGroupAsync(Group group, string correlationId);
    }
}

