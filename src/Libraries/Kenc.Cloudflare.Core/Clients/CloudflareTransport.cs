namespace Kenc.Cloudflare.Core.Clients
{
    using System;
    using System.Net.Http;

    /// <summary>
    /// What the entity clients share to talk to the API.
    /// </summary>
    internal sealed class CloudflareTransport
    {
        private readonly Func<HttpClient> _httpClientAccessor;

        public CloudflareTransport(HttpClient httpClient)
        {
            _ = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _httpClientAccessor = () => httpClient;
            Instrumentation = OperationInstrumentation.Default;
        }

        /// <param name="httpClientAccessor">Called for every request, so handler rotation keeps working in singletons.</param>
        /// <param name="instrumentation">Reports the operations.</param>
        public CloudflareTransport(Func<HttpClient> httpClientAccessor, OperationInstrumentation instrumentation)
        {
            _httpClientAccessor = httpClientAccessor;
            Instrumentation = instrumentation;
        }

        public OperationInstrumentation Instrumentation { get; }

        public HttpClient HttpClient => _httpClientAccessor();
    }
}
