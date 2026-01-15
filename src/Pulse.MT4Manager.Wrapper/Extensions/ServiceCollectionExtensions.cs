using System;
using Microsoft.Extensions.DependencyInjection;
using Pulse.MT4Manager.Wrapper.Configuration;

namespace Pulse.MT4Manager.Wrapper.Extensions
{
    /// <summary>
    /// Extension methods for registering MT4 Manager Wrapper services
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Register MT4 Manager Wrapper services and configuration
        /// Note: This only registers the configuration. Implementations should be registered by adapter projects.
        /// </summary>
        /// <param name="services">Service collection</param>
        /// <param name="configure">Optional configuration action</param>
        /// <returns>Service collection for chaining</returns>
        public static IServiceCollection AddMT4ManagerWrapper(
            this IServiceCollection services,
            Action<MT4WrapperOptions>? configure = null)
        {
            if (services == null)
                throw new ArgumentNullException(nameof(services));

            // Register options
            if (configure != null)
            {
                services.Configure(configure);
            }
            else
            {
                services.Configure<MT4WrapperOptions>(_ => { });
            }

            // Note: Interface registrations (IMT4ConnectionFactory, IMT4DataProvider, IMT4PumpReceiver)
            // should be done by adapter projects that provide implementations.
            // This method only registers the configuration.

            return services;
        }
    }
}
