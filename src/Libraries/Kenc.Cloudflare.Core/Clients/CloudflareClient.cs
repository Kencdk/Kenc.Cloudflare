namespace Kenc.Cloudflare.Core.Clients
{
    using System;
    using System.Net.Http;
    using System.Reflection;
    using System.Runtime.InteropServices;
    using Kenc.Cloudflare.Core.Clients.EntityClients;
    using Microsoft.Extensions.Options;

    /// <summary>
    /// Implementation of <see cref="ICloudflareClient"/> for interacting with the Cloudflare API.
    /// </summary>
    /// <inheritdoc/>
    public class CloudflareClient : ICloudflareClient
    {
        internal static string UserAgent { get; } = CreateUserAgent();

        public ZoneClient Zones { get; private set; }

        public UserClient UserClient { get; private set; }

        public ZoneDNSSettingsClient ZoneDNSSettingsClient { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="CloudflareClient"/> class.
        /// </summary>
        /// <param name="httpClientFactory">Factory for the client to send requests with.</param>
        /// <param name="options">Endpoint and credentials to use.</param>
        /// <exception cref="ArgumentNullException">Throws when any of the parameters are null or <see cref="string.Empty"/></exception>
        public CloudflareClient(IHttpClientFactory httpClientFactory, IOptions<CloudflareClientOptions> options)
        {
            var cloudflareOptions = options.Value ?? throw new ArgumentNullException($"{nameof(options)}.{nameof(options.Value)}");
            if (cloudflareOptions.Endpoint == null)
            {
                throw new ArgumentNullException($"{nameof(options)}.{nameof(options.Value)}.{nameof(options.Value.Endpoint)}");
            }
            _ = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));

            var httpClient = httpClientFactory.CreateClient("Cloudflare");

            // are we using ApiKey or UserToken?
            if (!string.IsNullOrEmpty(cloudflareOptions.UserToken))
            {
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", $"Bearer {cloudflareOptions.UserToken}");
            }
            else
            {
                if (string.IsNullOrEmpty(cloudflareOptions.ApiKey))
                {
                    // must specify either a user token or an API key.
                    throw new ArgumentNullException($"{nameof(options)}.{nameof(options.Value)}.{nameof(cloudflareOptions.ApiKey)}");
                }
                else if (string.IsNullOrEmpty(cloudflareOptions.Username))
                {
                    throw new ArgumentNullException($"{nameof(options)}.{nameof(options.Value)}.{nameof(cloudflareOptions.Username)}");
                }

                httpClient.DefaultRequestHeaders.Add(CloudflareAuthenticationHandler.ApiKeyHeader, cloudflareOptions.ApiKey);
                httpClient.DefaultRequestHeaders.Add(CloudflareAuthenticationHandler.UsernameHeader, cloudflareOptions.Username);
            }

            httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);

            var transport = new CloudflareTransport(httpClient);
            var endpoint = EnsureTrailingSlash(cloudflareOptions.Endpoint);
            Zones = new ZoneClient(transport, endpoint);
            UserClient = new UserClient(transport, endpoint);
            ZoneDNSSettingsClient = new ZoneDNSSettingsClient(transport, endpoint);
        }

        /// <remarks>The transport's message handlers must add the credentials.</remarks>
        internal CloudflareClient(CloudflareTransport transport, Uri endpoint)
        {
            endpoint = EnsureTrailingSlash(endpoint);
            Zones = new ZoneClient(transport, endpoint);
            UserClient = new UserClient(transport, endpoint);
            ZoneDNSSettingsClient = new ZoneDNSSettingsClient(transport, endpoint);
        }

        // Without the slash, relative URIs would replace the last path segment.
        private static Uri EnsureTrailingSlash(Uri endpoint)
        {
            return endpoint.AbsoluteUri.EndsWith('/') ? endpoint : new Uri(endpoint.AbsoluteUri + "/");
        }

        private static string CreateUserAgent()
        {
            var version = typeof(CloudflareClient).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version;
            return $"Kenc.Cloudflare/{version} ({RuntimeInformation.OSDescription} {RuntimeInformation.ProcessArchitecture})";
        }
    }
}
