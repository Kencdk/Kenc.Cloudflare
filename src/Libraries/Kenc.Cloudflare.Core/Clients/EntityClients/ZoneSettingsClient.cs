namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Entities;

    /// <summary>
    /// Client for interacting with Zone Settings, https://api.cloudflare.com/#zone-settings-properties
    /// </summary>
    public class ZoneSettingsClient : CloudflareEntityClient, IZoneSettingsClient
    {
        private const string EntityNamePlural = "settings";

        /// <summary>
        /// Path segment of the settings entity. The casing is part of the published API.
        /// </summary>
        public static readonly string entityNamePlural = EntityNamePlural;

        private readonly Uri _baseUri;

        public ZoneSettingsClient(HttpClient httpClient, Uri baseUri) : this(new CloudflareTransport(httpClient), baseUri)
        {
        }

        internal ZoneSettingsClient(CloudflareTransport transport, Uri baseUri) : base(transport)
        {
            this._baseUri = baseUri ?? throw new ArgumentNullException(nameof(baseUri));
        }

        public async Task<EntityList<ZoneSetting>> ListAsync(string zoneIdentifier, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(zoneIdentifier))
            {
                throw new ArgumentNullException(nameof(zoneIdentifier));
            }

            var uri = new Uri(_baseUri, $"{ZoneClient.EntityNamePlural}/{Uri.EscapeDataString(zoneIdentifier)}/{EntityNamePlural}");
            return await SendAsync<EntityList<ZoneSetting>>("ZoneSettings.List", HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);
        }

        public async Task<ZoneSetting> GetAsync(string zoneIdentifier, string name, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(zoneIdentifier))
            {
                throw new ArgumentNullException(nameof(zoneIdentifier));
            }

            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            var uri = new Uri(_baseUri, $"{ZoneClient.EntityNamePlural}/{Uri.EscapeDataString(zoneIdentifier)}/{EntityNamePlural}/{Uri.EscapeDataString(name)}");
            return await SendAsync<ZoneSetting>("ZoneSettings.Get", HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);
        }
    }
}
