namespace Kenc.Cloudflare.Core.Tests.Mocks
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Answers every request with the configured response and records what was sent.
    /// </summary>
    public class RecordingHttpMessageHandler : HttpMessageHandler
    {
        public string ResponseBody { get; set; } = Envelope("{}");

        public HttpStatusCode StatusCode { get; set; } = HttpStatusCode.OK;

        public Func<HttpRequestMessage, string> Responder { get; set; }

        public Exception Exception { get; set; }

        public List<HttpRequestMessage> Requests { get; } = [];

        public string LastBody { get; private set; }

        public string LastContentType { get; private set; }

        public static string Envelope(string result)
        {
            return $$"""{"success":true,"errors":[],"messages":[],"result":{{result}}}""";
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            LastContentType = request.Content?.Headers.ContentType?.ToString();
            LastBody = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (Exception != null)
            {
                throw Exception;
            }

            return new HttpResponseMessage(StatusCode)
            {
                RequestMessage = request,
                Content = new StringContent(Responder?.Invoke(request) ?? ResponseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
