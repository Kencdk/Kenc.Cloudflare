namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.Helpers;
    using Kenc.Cloudflare.Core.Payloads;

    /// <inheritdoc cref="IZoneDNSSettingsClient"/>
    public class ZoneDNSSettingsClient : CloudflareEntityClient, IZoneDNSSettingsClient
    {
        public static readonly string EntityNamePlural = "dns_records";

        private const int ListAllPageSize = 100;

        private readonly Uri _baseUri;

        /// <summary>
        /// Initializes a new instance of the <see cref="ZoneDNSSettingsClient"/> class.
        /// </summary>
        /// <param name="httpClient">Client to use to send requests.</param>
        /// <param name="baseUri">Base URI of the API.</param>
        public ZoneDNSSettingsClient(HttpClient httpClient, Uri baseUri) : this(new CloudflareTransport(httpClient), baseUri)
        {
        }

        internal ZoneDNSSettingsClient(CloudflareTransport transport, Uri baseUri) : base(transport)
        {
            _baseUri = baseUri ?? throw new ArgumentNullException(nameof(baseUri));
        }

        public async Task<DNSRecord> CreateRecordAsync(string zoneIdentifier, string name, DNSRecordType type, string content, int? ttl = null, int? priority = null, bool? proxied = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(zoneIdentifier))
            {
                throw new ArgumentNullException(nameof(zoneIdentifier));
            }

            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (string.IsNullOrEmpty(content))
            {
                throw new ArgumentNullException(nameof(content));
            }

            var payload = new CreateDNSRecord(name, type, content, ttl, priority, proxied);
            return await SendAsync<CreateDNSRecord, DNSRecord>("DnsRecords.Create", HttpMethod.Post, new Uri(_baseUri, $"zones/{Uri.EscapeDataString(zoneIdentifier)}/{EntityNamePlural}"), payload, cancellationToken).ConfigureAwait(false);
        }

        public async Task<DNSRecord> GetAsync(string zoneIdentifier, string name, CancellationToken cancellationToken = default)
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
            return await SendAsync<DNSRecord>("DnsRecords.Get", HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);
        }

        public async Task<EntityList<DNSRecord>> ListAsync(string zoneIdentifier, DNSRecordType? type = null, string? name = null, string? content = null, int? page = null, int? perPage = null, string? order = null, Direction? direction = null, Match? match = null, CancellationToken cancellationToken = default)
        {
            var uri = CreateListUri(zoneIdentifier, type, name, content, page, perPage, order, direction, match);
            return await SendAsync<EntityList<DNSRecord>>("DnsRecords.List", HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);
        }

        public IAsyncEnumerable<DNSRecord> ListAllAsync(string zoneIdentifier, DNSRecordType? type = null, string? name = null, string? content = null, string? order = null, Direction? direction = null, Match? match = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(zoneIdentifier))
            {
                throw new ArgumentNullException(nameof(zoneIdentifier));
            }

            return ListAllAsync<DNSRecord>("DnsRecords.List", page => CreateListUri(zoneIdentifier, type, name, content, page, ListAllPageSize, order, direction, match), ListAllPageSize, cancellationToken);
        }

        private Uri CreateListUri(string zoneIdentifier, DNSRecordType? type, string? name, string? content, int? page, int? perPage, string? order, Direction? direction, Match? match)
        {
            var parameters = new List<string>();
            if (type.HasValue)
            {
                parameters.Add($"{nameof(type)}={type.ConvertToString()}");
            }

            if (!string.IsNullOrEmpty(name))
            {
                parameters.Add($"{nameof(name)}={Uri.EscapeDataString(name)}");
            }

            if (!string.IsNullOrEmpty(content))
            {
                parameters.Add($"{nameof(content)}={Uri.EscapeDataString(content)}");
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

            var queryString = string.Empty;
            if (parameters.Count != 0)
            {
                queryString = "?" + string.Join('&', parameters);
            }

            return new Uri(_baseUri, $"{ZoneClient.EntityNamePlural}/{Uri.EscapeDataString(zoneIdentifier)}/{EntityNamePlural}{queryString}");
        }

        public async Task<DNSRecord> UpdateRecordAsync(string recordId, string zoneIdentififer, string name, DNSRecordType type, string content, int ttl, bool proxied, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(zoneIdentififer))
            {
                throw new ArgumentNullException(nameof(zoneIdentififer));
            }

            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException(nameof(name));
            }

            if (string.IsNullOrEmpty(content))
            {
                throw new ArgumentNullException(nameof(content));
            }

            var payload = new UpdateDNSRecord(name, type, content, ttl, proxied);
            var uri = new Uri(_baseUri, $"zones/{Uri.EscapeDataString(zoneIdentififer)}/{EntityNamePlural}/{Uri.EscapeDataString(recordId)}");
            return await SendAsync<UpdateDNSRecord, DNSRecord>("DnsRecords.Update", HttpMethod.Put, uri, payload, cancellationToken).ConfigureAwait(false);
        }

        public Task<DNSRecord> UpdateRecordAsync(DNSRecord dnsRecord, CancellationToken cancellationToken = default)
        {
            return UpdateRecordAsync(dnsRecord.Id, dnsRecord.ZoneId, dnsRecord.Name, dnsRecord.Type, dnsRecord.Content, dnsRecord.TimeToLive, dnsRecord.Proxied, cancellationToken);
        }

        public async Task<DNSRecord> PatchDNSRecordAsync(string recordId, string zoneIdentififer, string name, DNSRecordType? type, string? content, int? ttl, bool? proxied, CancellationToken cancellationToken = default)
        {
            _ = string.IsNullOrEmpty(name) ? throw new ArgumentNullException(nameof(name)) : name;
            _ = string.IsNullOrEmpty(recordId) ? throw new ArgumentNullException(nameof(recordId)) : recordId;
            _ = string.IsNullOrEmpty(zoneIdentififer) ? throw new ArgumentNullException(nameof(zoneIdentififer)) : zoneIdentififer;

            var payload = new UpdateDNSRecord(name, type, content, ttl, proxied);
            var uri = new Uri(_baseUri, $"zones/{Uri.EscapeDataString(zoneIdentififer)}/{EntityNamePlural}/{Uri.EscapeDataString(recordId)}");
            return await SendAsync<UpdateDNSRecord, DNSRecord>("DnsRecords.Patch", HttpMethod.Patch, uri, payload, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IdResult> DeleteRecordAsync(DNSRecord record, CancellationToken cancellationToken = default)
        {
            var uri = new Uri(_baseUri, $"{ZoneClient.EntityNamePlural}/{Uri.EscapeDataString(record.ZoneId)}/{EntityNamePlural}/{Uri.EscapeDataString(record.Id)}");
            return await SendAsync<IdResult>("DnsRecords.Delete", HttpMethod.Delete, uri, cancellationToken).ConfigureAwait(false);
        }
    }
}
