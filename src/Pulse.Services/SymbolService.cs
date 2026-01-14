using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Pulse.Abstractions.Contracts.Services;
using Pulse.Abstractions.Models;

namespace Pulse.Services
{
    public class SymbolService : ISymbolService
    {
        private readonly ILogger<SymbolService> _logger;
        
        public SymbolService(ILogger<SymbolService> logger)
        {
            _logger = logger;
        }
        
        public Task SendSymbolsAsync(Symbol symbol, string correlationId)
        {
            _logger.LogDebug("Sending symbol {Name}. CorrelationId: {CorrelationId}", 
                symbol.Name, correlationId);
            return Task.CompletedTask;
        }
        
        public Task SymbolAddAsync(string product, string correlationId)
        {
            _logger.LogDebug("Adding symbol {Product}. CorrelationId: {CorrelationId}", 
                product, correlationId);
            return Task.CompletedTask;
        }
    }
}

