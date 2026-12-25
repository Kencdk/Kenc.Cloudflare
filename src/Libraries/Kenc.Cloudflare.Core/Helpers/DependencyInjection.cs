namespace Kenc.Cloudflare.Core
{
    using System;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using System.Net.Http;
    using Kenc.Cloudflare.Core.Clients;
    using Kenc.Cloudflare.Core.Clients.EntityClients;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.DependencyInjection.Extensions;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;

    public static class DependencyInjection
    {
        private const string HttpClientName = "Cloudflare";

        /// <summary>
        /// Add <see cref="ICloudflareClient"/> to dependency injection.
        /// </summary>
        /// <param name="serviceCollection">Service collection to add it to</param>
        /// <param name="configuration">Configuration to parse <see cref="CloudflareClientOptions"/> from.</param>
        /// <returns>The service collection.</returns>
        public static IServiceCollection AddCloudflareClient(this IServiceCollection serviceCollection, IConfiguration configuration)
        {
            _ = configuration ?? throw new ArgumentNullException(nameof(configuration));

            serviceCollection.Configure<CloudflareClientOptions>(configuration);
            AddClient(serviceCollection, name: null);
            return serviceCollection;
        }

        /// <summary>
        /// Add <see cref="ICloudflareClient"/> and its entity clients, such as <see cref="IZoneClient"/>, to dependency injection.
        /// </summary>
        /// <param name="serviceCollection">Service collection to add it to.</param>
        /// <param name="configureOptions">Configures the options.</param>
        /// <returns>A builder to customize the underlying <see cref="HttpClient"/>.</returns>
        public static IHttpClientBuilder AddCloudflareClient(this IServiceCollection serviceCollection, Action<CloudflareClientOptions> configureOptions)
        {
            _ = configureOptions ?? throw new ArgumentNullException(nameof(configureOptions));

            serviceCollection.Configure(configureOptions);
            return AddClient(serviceCollection, name: null);
        }

        /// <summary>
        /// Add a client as a keyed service, to use several Cloudflare accounts side by side.
        /// </summary>
        /// <param name="serviceCollection">Service collection to add it to.</param>
        /// <param name="name">Service key of the client, and name of its <see cref="CloudflareClientOptions"/>.</param>
        /// <param name="configuration">Configuration to parse <see cref="CloudflareClientOptions"/> from.</param>
        /// <returns>A builder to customize the underlying <see cref="HttpClient"/>.</returns>
        public static IHttpClientBuilder AddCloudflareClient(this IServiceCollection serviceCollection, string name, IConfiguration configuration)
        {
            ThrowIfNullOrEmpty(name);
            _ = configuration ?? throw new ArgumentNullException(nameof(configuration));

            serviceCollection.Configure<CloudflareClientOptions>(name, configuration);
            return AddClient(serviceCollection, name);
        }

        /// <summary>
        /// Add a client as a keyed service, to use several Cloudflare accounts side by side.
        /// </summary>
        /// <param name="serviceCollection">Service collection to add it to.</param>
        /// <param name="name">Service key of the client, and name of its <see cref="CloudflareClientOptions"/>.</param>
        /// <param name="configureOptions">Configures the options.</param>
        /// <returns>A builder to customize the underlying <see cref="HttpClient"/>.</returns>
        public static IHttpClientBuilder AddCloudflareClient(this IServiceCollection serviceCollection, string name, Action<CloudflareClientOptions> configureOptions)
        {
            ThrowIfNullOrEmpty(name);
            _ = configureOptions ?? throw new ArgumentNullException(nameof(configureOptions));

            serviceCollection.Configure(name, configureOptions);
            return AddClient(serviceCollection, name);
        }

        private static IHttpClientBuilder AddClient(IServiceCollection services, string? name)
        {
            var optionsName = name ?? Options.DefaultName;
            var httpClientName = name == null ? HttpClientName : $"{HttpClientName}:{name}";
            var builder = services.AddHttpClient(httpClientName);

            // Message handlers accumulate, so only the first call for a name may add them.
            if (services.Any(service => service.ServiceType == typeof(Registration) && service.ImplementationInstance is Registration registration && registration.Name == name))
            {
                return builder;
            }

            services.AddSingleton(new Registration(name));
            services.AddOptions<CloudflareClientOptions>(optionsName).ValidateOnStart();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<CloudflareClientOptions>, CloudflareClientOptionsValidator>());

            builder
                .ConfigureHttpClient(client => client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", CloudflareClient.UserAgent))
                // The factory requires a new handler instance each time it builds a pipeline.
                .AddHttpMessageHandler(provider => new CloudflareAuthenticationHandler(provider.GetRequiredService<IOptionsMonitor<CloudflareClientOptions>>(), optionsName));

            if (name == null)
            {
                services.TryAddSingleton<ICloudflareClient>(provider => CreateClient(provider, optionsName, httpClientName));
                services.TryAddSingleton<IZoneClient>(provider => provider.GetRequiredService<ICloudflareClient>().Zones);
                services.TryAddSingleton<IZoneSettingsClient>(provider => provider.GetRequiredService<ICloudflareClient>().Zones.Settings);
                services.TryAddSingleton<IZoneDNSSettingsClient>(provider => provider.GetRequiredService<ICloudflareClient>().ZoneDNSSettingsClient);
                services.TryAddSingleton<IUserClient>(provider => provider.GetRequiredService<ICloudflareClient>().UserClient);
                services.TryAddSingleton<IUserTokensClient>(provider => provider.GetRequiredService<ICloudflareClient>().UserClient.UserTokenClient);
            }
            else
            {
                services.TryAddKeyedSingleton<ICloudflareClient>(name, (provider, _) => CreateClient(provider, optionsName, httpClientName));
                services.TryAddKeyedSingleton<IZoneClient>(name, (provider, key) => provider.GetRequiredKeyedService<ICloudflareClient>(key).Zones);
                services.TryAddKeyedSingleton<IZoneSettingsClient>(name, (provider, key) => provider.GetRequiredKeyedService<ICloudflareClient>(key).Zones.Settings);
                services.TryAddKeyedSingleton<IZoneDNSSettingsClient>(name, (provider, key) => provider.GetRequiredKeyedService<ICloudflareClient>(key).ZoneDNSSettingsClient);
                services.TryAddKeyedSingleton<IUserClient>(name, (provider, key) => provider.GetRequiredKeyedService<ICloudflareClient>(key).UserClient);
                services.TryAddKeyedSingleton<IUserTokensClient>(name, (provider, key) => provider.GetRequiredKeyedService<ICloudflareClient>(key).UserClient.UserTokenClient);
            }

            return builder;
        }

        private static CloudflareClient CreateClient(IServiceProvider provider, string optionsName, string httpClientName)
        {
            var options = provider.GetRequiredService<IOptionsMonitor<CloudflareClientOptions>>().Get(optionsName);
            var httpClientFactory = provider.GetRequiredService<IHttpClientFactory>();
            var instrumentation = OperationInstrumentation.Create(provider.GetService<IMeterFactory>(), provider.GetRequiredService<ILogger<CloudflareClient>>());
            var transport = new CloudflareTransport(() => httpClientFactory.CreateClient(httpClientName), instrumentation);
            return new CloudflareClient(transport, options.Endpoint!);
        }

        private static void ThrowIfNullOrEmpty(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name));
            }
        }

        private sealed class Registration
        {
            public Registration(string? name)
            {
                Name = name;
            }

            public string? Name { get; }
        }
    }
}
