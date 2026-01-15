using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Pulse.MT4Manager.Wrapper.Contracts;
using Pulse.MT4Manager.Adapter.MetaTrader4.ConnectionPool;
using Pulse.MT4Manager.Adapter.MetaTrader4.Implementation;

namespace Pulse.MT4Manager.Adapter.MetaTrader4.Extensions
{
    /// <summary>
    /// Extension methods for registering MetaTrader4 adapter services
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Register MetaTrader4 adapter implementations
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <returns>Service collection for chaining</returns>
        public static IServiceCollection AddMetaTrader4Adapter(this IServiceCollection services)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            // Register connection pool as singleton
            services.AddSingleton<MT4ConnectionPool>(sp =>
            {
                var logger = sp.GetRequiredService<ILogger<MT4ConnectionPool>>();
                var options = sp.GetService<Microsoft.Extensions.Options.IOptions<Pulse.MT4Manager.Wrapper.Configuration.MT4WrapperOptions>>();
                return new MT4ConnectionPool(logger, options);
            });

            // Register connection factory as singleton
            services.AddSingleton<IMT4ConnectionFactory>(sp =>
            {
                var pool = sp.GetRequiredService<MT4ConnectionPool>();
                var logger = sp.GetRequiredService<ILogger<MT4ConnectionFactory>>();
                var options = sp.GetService<Microsoft.Extensions.Options.IOptions<Pulse.MT4Manager.Wrapper.Configuration.MT4WrapperOptions>>();
                return new MT4ConnectionFactory(pool, logger, options);
            });

            // Register data provider as scoped (uses connection from pool)
            services.AddScoped<IMT4DataProvider>(sp =>
            {
                var pool = sp.GetRequiredService<MT4ConnectionPool>();
                var logger = sp.GetRequiredService<ILogger<MT4DataProvider>>();
                return new MT4DataProvider(pool, logger);
            });

            // Register pump receiver as singleton (one instance for the application)
            services.AddSingleton<IMT4PumpReceiver>(sp =>
            {
                var pool = sp.GetRequiredService<MT4ConnectionPool>();
                var logger = sp.GetRequiredService<ILogger<MT4PumpReceiver>>();
                return new MT4PumpReceiver(pool, logger);
            });

            return services;
        }
    }
}
