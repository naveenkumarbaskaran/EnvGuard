#if NET8_0_OR_GREATER
using Microsoft.Extensions.DependencyInjection;

namespace EnvGuard
{
    /// <summary>
    /// Extension methods for registering EnvGuard-validated configuration in DI.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Validates all [EnvVar] properties on <typeparamref name="T"/> and registers
        /// the validated instance as a singleton in the DI container.
        /// Throws <see cref="EnvGuardException"/> at startup if any required variables
        /// are missing or malformed — never in production request paths.
        /// </summary>
        /// <typeparam name="T">Configuration class with [EnvVar] properties.</typeparam>
        /// <param name="services">The service collection.</param>
        /// <returns>The service collection for chaining.</returns>
        public static IServiceCollection AddEnvGuard<T>(this IServiceCollection services) where T : class, new()
        {
            var instance = EnvGuardValidator.Validate<T>();
            services.AddSingleton(instance);
            return services;
        }

        /// <summary>
        /// Validates and registers with a custom env var lookup function (e.g., from IConfiguration).
        /// </summary>
        /// <typeparam name="T">Configuration class with [EnvVar] properties.</typeparam>
        /// <param name="services">The service collection.</param>
        /// <param name="envLookup">Custom function to resolve env var values.</param>
        /// <returns>The service collection for chaining.</returns>
        public static IServiceCollection AddEnvGuard<T>(
            this IServiceCollection services,
            System.Func<string, string?> envLookup) where T : class, new()
        {
            var instance = EnvGuardValidator.Validate<T>(envLookup);
            services.AddSingleton(instance);
            return services;
        }
    }
}
#endif
