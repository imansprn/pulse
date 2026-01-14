using System.Threading.Tasks;
using Pulse.Abstractions.Models;

namespace Pulse.Abstractions.Contracts.Services
{
    public interface ISymbolService
    {
        Task SendSymbolsAsync(Symbol symbol, string correlationId);
        Task SymbolAddAsync(string product, string correlationId);
    }
}

