namespace Kenc.Cloudflare.Core
{
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Exceptions;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// Client handler that throws <see cref="CloudflareException"/> in case of error responses and fixes headers.
    /// </summary>
    /// <remarks>
    /// The clients in this library do this themselves. In their pipeline, this handler would hide error responses from retry handlers.
    /// </remarks>
    public partial class ApiClientHandler : DelegatingHandler
    {
        private readonly ILogger<ApiClientHandler> _logger;

        public ApiClientHandler() : this(NullLogger<ApiClientHandler>.Instance)
        {
        }

        public ApiClientHandler(ILogger<ApiClientHandler> logger) : base()
        {
            this._logger = logger ?? NullLogger<ApiClientHandler>.Instance;
        }

        internal ApiClientHandler(HttpMessageHandler innerHandler) : base(innerHandler)
        {
            _logger = NullLogger<ApiClientHandler>.Instance;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            // cloudflare does not expect a charset in the content-type header.
            if (request.Content?.Headers.ContentType != null)
            {
                request.Content.Headers.ContentType.CharSet = string.Empty;
            }

            var httpResponseMessage = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (!httpResponseMessage.IsSuccessStatusCode)
            {
                LogUnsuccessfulStatusCode(_logger, httpResponseMessage.StatusCode);

                using (httpResponseMessage)
                {
                    throw await CloudflareErrorReader.ReadAsync(httpResponseMessage, cancellationToken).ConfigureAwait(false);
                }
            }

            return httpResponseMessage;
        }

        [LoggerMessage(EventId = 2, EventName = "UnsuccessfulStatusCode", Level = LogLevel.Warning, Message = "Encountered a non-positive http status code {StatusCode}")]
        private static partial void LogUnsuccessfulStatusCode(ILogger logger, HttpStatusCode statusCode);
    }
}
