namespace Kenc.Cloudflare.Core
{
    using System;
    using Kenc.Cloudflare.Core.Clients;

    public class CloudflareClientOptions
    {
        /// <summary>
        /// Api Key to use with Cloudflare client.
        /// </summary>
        public string? ApiKey { get; set; }

        /// <summary>
        /// Username for cloudflare client.
        /// </summary>
        public string? Username { get; set; }

        /// <summary>
        /// Api endpoint to use with Cloudflare client. Defaults to <see cref="CloudflareAPIEndpoint.V4Endpoint"/>.
        /// </summary>
        public Uri? Endpoint { get; set; } = CloudflareAPIEndpoint.V4Endpoint;

        /// <summary>
        /// User token to use instead of API key / username pair.
        /// </summary>
        public string? UserToken { get; set; }
    }
}
