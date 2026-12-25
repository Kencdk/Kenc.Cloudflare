namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.Helpers;
    using Kenc.Cloudflare.Core.PayloadEntities;
    using Kenc.Cloudflare.Core.Payloads;

    /// <inheritdoc cref="IZoneClient"/>
    public class ZoneClient : CloudflareEntityClient, IZoneClient
    {
        public static readonly string EntityNamePlural = "zones";

        private const int ListAllPageSize = 50;

        private readonly Uri _baseUri;

        public ZoneSettingsClient Settings { get; private set; }

        public ZoneDNSSettingsClient DNSSettings { get; private set; }

        IZoneSettingsClient IZoneClient.Settings => Settings;

        IZoneDNSSettingsClient IZoneClient.DNSSettings => DNSSettings;

        /// <summary>
        /// Initializes a new instance of the <see cref="ZoneClient"/> class.
        /// </summary>
        /// <param name="httpClient">Client to use to send requests.</param>
        /// <param name="baseUri">Base URI of the API.</param>
        public ZoneClient(HttpClient httpClient, Uri baseUri) : this(new CloudflareTransport(httpClient), baseUri)
        {
        }

        internal ZoneClient(CloudflareTransport transport, Uri baseUri) : base(transport)
        {
            _baseUri = baseUri ?? throw new ArgumentNullException(nameof(baseUri));

            Settings = new ZoneSettingsClient(transport, baseUri);
            DNSSettings = new ZoneDNSSettingsClient(transport, baseUri);
        }

        public async Task<Zone> CreateAsync(string name, Account account, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (string.IsNullOrEmpty(account.Name))
            {
                throw new ArgumentNullException($"{nameof(account)}.{nameof(account.Name)}");
            }

            if (string.IsNullOrEmpty(account.Id))
            {
                throw new ArgumentNullException($"{nameof(account)}.{nameof(account.Id)}");
            }

            var payload = new CreateZonePayload(name, account);
            return await SendAsync<CreateZonePayload, Zone>("Zones.Create", HttpMethod.Post, new Uri(_baseUri, EntityNamePlural), payload, cancellationToken).ConfigureAwait(false);
        }

        public async Task<Zone> GetAsync(string identifier, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                throw new ArgumentNullException(nameof(identifier));
            }

            return await SendAsync<Zone>("Zones.Get", HttpMethod.Get, new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(identifier)}"), cancellationToken).ConfigureAwait(false);
        }

        public async Task<IList<Zone>> ListAsync(string? domain = null, ZoneStatus? status = null, int? page = null, int? perPage = null, string? order = null, Direction? direction = null, Match? match = null, CancellationToken cancellationToken = default)
        {
            var uri = CreateListUri(domain, status, page, perPage, order, direction, match);
            return await SendAsync<EntityList<Zone>>("Zones.List", HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);
        }

        public IAsyncEnumerable<Zone> ListAllAsync(string? domain = null, ZoneStatus? status = null, string? order = null, Direction? direction = null, Match? match = null, CancellationToken cancellationToken = default)
        {
            return ListAllAsync<Zone>("Zones.List", page => CreateListUri(domain, status, page, ListAllPageSize, order, direction, match), ListAllPageSize, cancellationToken);
        }

        private Uri CreateListUri(string? domain, ZoneStatus? status, int? page, int? perPage, string? order, Direction? direction, Match? match)
        {
            var parameters = new List<string>();
            if (!string.IsNullOrEmpty(domain))
            {
                parameters.Add($"name={Uri.EscapeDataString(domain)}");
            }

            if (status.HasValue)
            {
                parameters.Add($"{nameof(status)}={status.ConvertToString()}");
            }

            if (page.HasValue)
            {
                parameters.Add($"{nameof(page)}={page}");
            }

            if (perPage.HasValue)
            {
                parameters.Add($"per_page={perPage}");
            }

            if (!string.IsNullOrEmpty(order))
            {
                parameters.Add($"{nameof(order)}={Uri.EscapeDataString(order)}");
            }

            if (direction.HasValue)
            {
                parameters.Add($"{nameof(direction)}={direction.ConvertToString()}");
            }

            if (match.HasValue)
            {
                parameters.Add($"{nameof(match)}={match.ConvertToString()}");
            }

            var queryString = parameters.Count != 0 ? $"?{string.Join('&', parameters)}" : string.Empty;

            return new Uri(_baseUri, $"{EntityNamePlural}{queryString}");
        }

        public async Task<Zone> PatchZoneAsync(string identifier, bool? paused = null, IList<string>? vanityNameServers = null, string? planId = null, CancellationToken cancellationToken = default)
        {
            var targetUri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(identifier)}");
            var payload = new UpdateZonePayload
            {
                Paused = paused,
                Plan = string.IsNullOrEmpty(planId) ? null : new Plan { Id = planId },
                VanityNameServers = vanityNameServers?.ToArray()
            };

            return await SendAsync<UpdateZonePayload, Zone>("Zones.Patch", HttpMethod.Patch, targetUri, payload, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IdResult> InitiateZoneActivationCheckAsync(string identifier, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                throw new ArgumentNullException(nameof(identifier));
            }

            var uri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(identifier)}/activation_check");
            return await SendAsync<IdResult>("Zones.CheckActivation", HttpMethod.Put, uri, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IdResult> PurgeAllFiles(string identifier, bool purgeEverything, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                throw new ArgumentNullException(nameof(identifier));
            }

            var uri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(identifier)}/purge_cache");
            var payload = new PurgeCachePayload(purgeEverything);
            return await SendAsync<PurgeCachePayload, IdResult>("Zones.PurgeCache", HttpMethod.Post, uri, payload, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IdResult> PurgeFilesByTagsOrHosts(string identifier, string[] tags, string[] hosts, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                throw new ArgumentNullException(nameof(identifier));
            }

            if ((tags == null || tags.Length == 0) && (hosts == null || hosts.Length == 0))
            {
                throw new ArgumentOutOfRangeException(nameof(tags), "Tags and hosts can't both be null/empty.");
            }

            var uri = new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(identifier)}/purge_cache");
            var payload = new PurgeFilesByTagsOrHostsPayload(tags ?? [], hosts ?? []);
            return await SendAsync<PurgeFilesByTagsOrHostsPayload, IdResult>("Zones.PurgeCache", HttpMethod.Post, uri, payload, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IdResult> DeleteAsync(string identifier, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(identifier))
            {
                throw new ArgumentNullException(nameof(identifier));
            }

            return await SendAsync<IdResult>("Zones.Delete", HttpMethod.Delete, new Uri(_baseUri, $"{EntityNamePlural}/{Uri.EscapeDataString(identifier)}"), cancellationToken).ConfigureAwait(false);
        }
    }
}
