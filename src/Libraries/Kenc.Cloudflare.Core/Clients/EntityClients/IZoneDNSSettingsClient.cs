namespace Kenc.Cloudflare.Core.Clients.EntityClients
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Kenc.Cloudflare.Core.Entities;

    /// <summary>
    /// Client for interacting with the DNS records of a zone.
    /// </summary>
    public interface IZoneDNSSettingsClient
    {
        /// <summary>
        /// Creates a new DNS record
        /// </summary>
        /// <param name="zoneIdentifier">Target zone identifier.</param>
        /// <param name="name">Target dns setting name.</param>
        /// <param name="type">DNS record type.</param>
        /// <param name="content">Content of the DNS record.</param>
        /// <param name="ttl">Time to live</param>
        /// <param name="priority">Priority</param>
        /// <param name="proxied">Whether traffic is proxied.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns><see cref="DNSRecord"/></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown when an error is returned from the Cloudflare API.</exception>
        Task<DNSRecord> CreateRecordAsync(string zoneIdentifier, string name, DNSRecordType type, string content, int? ttl = null, int? priority = null, bool? proxied = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a single DNS record.
        /// </summary>
        /// <param name="zoneIdentifier">Target zone identifier.</param>
        /// <param name="name">Target dns setting name.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns><see cref="DNSRecord"/></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown when an error is returned from the Cloudflare API.</exception>
        Task<DNSRecord> GetAsync(string zoneIdentifier, string name, CancellationToken cancellationToken = default);

        /// <summary>
        /// List, search, sort, and filter a zones' DNS records.
        /// </summary>
        /// <param name="zoneIdentifier">Target zone identifier.</param>
        /// <param name="type">DNS record type.</param>
        /// <param name="name">DNS record name.</param>
        /// <param name="content">DNS record content.</param>
        /// <param name="page">Page number of paginated results.</param>
        /// <param name="perPage">Number of DNS records per page.</param>
        /// <param name="order">Field to order records by.</param>
        /// <param name="direction">Direction to order domains.</param>
        /// <param name="match">Whether to match all search requirements or at least one (any).</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns><see cref="EntityList{DNSRecord}" /></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown when an error is returned from the Cloudflare API.</exception>
        Task<EntityList<DNSRecord>> ListAsync(string zoneIdentifier, DNSRecordType? type = null, string? name = null, string? content = null, int? page = null, int? perPage = null, string? order = null, Direction? direction = null, Match? match = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Update a DNS record.
        /// </summary>
        /// <param name="recordId">Record id.</param>
        /// <param name="zoneIdentififer">Zone identifier.</param>
        /// <param name="name">Name of the entry.</param>
        /// <param name="type">DNS entry type</param>
        /// <param name="content">DNS entry content.</param>
        /// <param name="ttl">Time to live.</param>
        /// <param name="proxied">Whether the connection should be proxied.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns><see cref="DNSRecord"/></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown when an error is returned from the Cloudflare API.</exception>
        Task<DNSRecord> UpdateRecordAsync(string recordId, string zoneIdentififer, string name, DNSRecordType type, string content, int ttl, bool proxied, CancellationToken cancellationToken = default);

        /// <summary>
        /// Update a DNS record.
        /// </summary>
        /// <param name="dnsRecord">Dns record object.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns><see cref="DNSRecord"/></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown when an error is returned from the Cloudflare API.</exception>
        Task<DNSRecord> UpdateRecordAsync(DNSRecord dnsRecord, CancellationToken cancellationToken = default);

        /// <summary>
        /// Patch a DNS record.
        /// Pass in the required fields along with any optional field.
        /// </summary>
        /// <param name="recordId">Record id.</param>
        /// <param name="zoneIdentififer">Zone identifier.</param>
        /// <param name="name">Name of the entry.</param>
        /// <param name="type">Type, optional. Will update record if specified.</param>
        /// <param name="content">Content, optional. Will update the record if specified.</param>
        /// <param name="ttl">Time to live, optional. Will update the record if specified.</param>
        /// <param name="proxied">Whether the connection should be proxied, optional. Will update the record if specified.</param>
        /// <param name="cancellationToken">Optional cancellation token.</param>
        /// <returns><see cref="DNSRecord"/></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown when an error is returned from the Cloudflare API.</exception>
        Task<DNSRecord> PatchDNSRecordAsync(string recordId, string zoneIdentififer, string name, DNSRecordType? type, string? content, int? ttl, bool? proxied, CancellationToken cancellationToken = default);

        /// <summary>
        /// Delete a single DNS record.
        /// </summary>
        /// <param name="record">DNS Record to delete.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns><see cref="IdResult"/></returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown when an error is returned from the Cloudflare API.</exception>
        Task<IdResult> DeleteRecordAsync(DNSRecord record, CancellationToken cancellationToken = default);

        /// <summary>
        /// Lists all DNS records of a zone, requesting further pages while the result is enumerated.
        /// </summary>
        /// <param name="zoneIdentifier">Target zone identifier.</param>
        /// <param name="type">DNS record type.</param>
        /// <param name="name">DNS record name.</param>
        /// <param name="content">DNS record content.</param>
        /// <param name="order">Field to order by.</param>
        /// <param name="direction">Sorting direction.</param>
        /// <param name="match">Whether to match all filters or at least one.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>All matching DNS records of a zone.</returns>
        /// <exception cref="Exceptions.CloudflareException">Thrown while enumerating when an error is returned from the Cloudflare API.</exception>
        IAsyncEnumerable<DNSRecord> ListAllAsync(string zoneIdentifier, DNSRecordType? type = null, string? name = null, string? content = null, string? order = null, Direction? direction = null, Match? match = null, CancellationToken cancellationToken = default);
    }
}
