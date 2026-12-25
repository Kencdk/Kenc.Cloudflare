namespace Kenc.Cloudflare.Core
{
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Options;

    /// <summary>
    /// Adds the currently configured credentials to each request, so rotated credentials apply without a restart.
    /// </summary>
    internal sealed class CloudflareAuthenticationHandler : DelegatingHandler
    {
        internal const string ApiKeyHeader = "X-Auth-Key";

        internal const string UsernameHeader = "X-Auth-Email";

        private readonly IOptionsMonitor<CloudflareClientOptions> _options;

        private readonly string _name;

        public CloudflareAuthenticationHandler(IOptionsMonitor<CloudflareClientOptions> options, string name)
        {
            _options = options;
            _name = name;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // A request can bring its own token, e.g. to verify it.
            if (request.Headers.Authorization == null)
            {
                var options = _options.Get(_name);
                if (!string.IsNullOrEmpty(options.UserToken))
                {
                    request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {options.UserToken}");
                }
                else
                {
                    // An outer retry handler sends the same request again.
                    request.Headers.Remove(ApiKeyHeader);
                    request.Headers.Remove(UsernameHeader);
                    request.Headers.Add(ApiKeyHeader, options.ApiKey);
                    request.Headers.Add(UsernameHeader, options.Username);
                }
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
