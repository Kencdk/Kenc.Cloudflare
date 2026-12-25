namespace Kenc.Cloudflare.Core.Clients
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.Globalization;
    using System.Net.Http;
    using System.Runtime.CompilerServices;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.Exceptions;
    using Kenc.Cloudflare.Core.JsonConverters;

    public abstract class CloudflareEntityClient
    {
        private const string ApplicationJsonMime = "application/json";

        private readonly CloudflareTransport _transport;

        protected CloudflareEntityClient(HttpClient httpClient) : this(new CloudflareTransport(httpClient))
        {
        }

        internal CloudflareEntityClient(CloudflareTransport transport)
        {
            _transport = transport;
        }

        /// <summary>
        /// Sends a GET request to the <paramref name="targetUri"/>.
        /// </summary>
        /// <typeparam name="T">Type of expected data to receive.</typeparam>
        /// <param name="targetUri">Endpoint to target.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Data returned from the server as <typeparamref name="T"/></returns>
        /// <exception cref="CloudflareException"></exception>
        protected Task<T> GetAsync<T>(Uri targetUri, CancellationToken cancellationToken)
        {
            return SendAsync<T>(HttpMethod.Get.Method, HttpMethod.Get, targetUri, cancellationToken);
        }

        /// <summary>
        /// Sends a <see cref="HttpRequestMessage"/>.
        /// </summary>
        /// <typeparam name="T">Type of expected data to receive.</typeparam>
        /// <param name="httpRequestMessage">Request to send.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Data returned from the server as <typeparamref name="T"/></returns>
        /// <exception cref="CloudflareException"></exception>
        protected Task<T> SendMessage<T>(HttpRequestMessage httpRequestMessage, CancellationToken cancellationToken)
        {
            return SendAsync<T>(httpRequestMessage.Method.Method, httpRequestMessage, cancellationToken);
        }

        /// <summary>
        /// Sends a PATCH request to the <paramref name="uri"/>.
        /// </summary>
        /// <typeparam name="TMessage">Type of data to send.</typeparam>
        /// <typeparam name="TResult">Type of expected data to receive.</typeparam>
        /// <param name="uri">Endpoint to target.</param>
        /// <param name="message">Object to send of type <typeparamref name="TMessage"/></param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Data returned from the server as <typeparamref name="TResult"/></returns>
        /// <exception cref="CloudflareException"></exception>
        protected Task<TResult> PatchAsync<TMessage, TResult>(Uri uri, TMessage message, CancellationToken cancellationToken = default)
        {
            return SendAsync<TMessage, TResult>(HttpMethod.Patch.Method, HttpMethod.Patch, uri, message, cancellationToken);
        }

        /// <summary>
        /// Sends a POST request to the <paramref name="uri"/>.
        /// </summary>
        /// <typeparam name="TMessage">Type of data to send.</typeparam>
        /// <typeparam name="TResult">Type of expected data to receive.</typeparam>
        /// <param name="uri">Endpoint to target.</param>
        /// <param name="message">Object to send of type <typeparamref name="TMessage"/></param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Data returned from the server as <typeparamref name="TResult"/></returns>
        /// <exception cref="CloudflareException"></exception>
        protected Task<TResult> PostAsync<TMessage, TResult>(Uri uri, TMessage message, CancellationToken cancellationToken = default)
        {
            return SendAsync<TMessage, TResult>(HttpMethod.Post.Method, HttpMethod.Post, uri, message, cancellationToken);
        }

        protected Task<TResult> DeleteAsync<TResult>(Uri uri, CancellationToken cancellationToken = default) where TResult : class, ICloudflareEntity
        {
            return SendAsync<TResult>(HttpMethod.Delete.Method, HttpMethod.Delete, uri, cancellationToken);
        }

        protected Task<TResult> PutAsync<TResult>(Uri uri, CancellationToken cancellationToken = default)
        {
            return SendAsync<TResult>(HttpMethod.Put.Method, HttpMethod.Put, uri, cancellationToken);
        }

        protected Task<TResult> PutAsync<TMessage, TResult>(Uri uri, TMessage payload, CancellationToken cancellationToken = default) where TMessage : class, ICloudflareEntity
        {
            return SendAsync<TMessage, TResult>(HttpMethod.Put.Method, HttpMethod.Put, uri, payload, cancellationToken);
        }

        internal async Task<TResult> SendAsync<TResult>(string operation, HttpMethod method, Uri uri, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(method, uri);
            return await SendAsync<TResult>(operation, request, cancellationToken).ConfigureAwait(false);
        }

        internal async Task<TResult> SendAsync<TMessage, TResult>(string operation, HttpMethod method, Uri uri, TMessage message, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(method, uri) { Content = SerializeContent(message) };
            return await SendAsync<TResult>(operation, request, cancellationToken).ConfigureAwait(false);
        }

        internal async Task<TResult> SendAsync<TResult>(string operation, HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var result = await SendForEnvelopeAsync<TResult>(operation, request, cancellationToken).ConfigureAwait(false);
            return result.Result;
        }

        /// <summary>
        /// Requests pages until the API reports that there are no more.
        /// </summary>
        /// <param name="operation">Low-cardinality name reported in telemetry.</param>
        /// <param name="createPageUri">Creates the URI for a page number.</param>
        /// <param name="perPage">Page size requested by <paramref name="createPageUri"/>.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        internal async IAsyncEnumerable<T> ListAllAsync<T>(string operation, Func<int, Uri> createPageUri, int perPage, [EnumeratorCancellation] CancellationToken cancellationToken)
            where T : ICloudflareEntity
        {
            var hasMore = true;
            for (var page = 1; hasMore; page++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, createPageUri(page));
                var envelope = await SendForEnvelopeAsync<EntityList<T>>(operation, request, cancellationToken).ConfigureAwait(false);
                var items = envelope.Result ?? [];
                foreach (var item in items)
                {
                    yield return item;
                }

                hasMore = HasMorePages(envelope.ResultInfo, items.Count, page, perPage);
            }
        }

        private static bool HasMorePages(ResultInfo? resultInfo, int itemCount, int page, int perPage)
        {
            if (itemCount == 0)
            {
                return false;
            }

            return resultInfo is { TotalPages: > 0 } ? page < resultInfo.TotalPages : itemCount >= perPage;
        }

        private Task<CloudflareResult<T>> SendForEnvelopeAsync<T>(string operation, HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _transport.Instrumentation.RunAsync(
                operation,
                async () =>
                {
                    using var response = await _transport.HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
                    return await ReadEnvelopeAsync<T>(response, cancellationToken).ConfigureAwait(false);
                },
                cancellationToken);
        }

        private static async Task<CloudflareResult<T>> ReadEnvelopeAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw await CloudflareErrorReader.ReadAsync(response, cancellationToken).ConfigureAwait(false);
            }

#if NET
            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
#else
            using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
#endif
            var envelope = await JsonSerializer.DeserializeAsync(stream, CloudflareJson.GetTypeInfo<CloudflareResult<T>>(), cancellationToken).ConfigureAwait(false)
                ?? throw new JsonException($"Failed to deserialize response body into {typeof(T).Name}.");

            if (!envelope.Success)
            {
                throw new CloudflareException(
                    envelope.Errors is { Count: > 0 }
                        ? envelope.Errors
                        : [new CloudflareApiError(((int)response.StatusCode).ToString(CultureInfo.InvariantCulture), "The API reported a failure without details.")],
                    response.StatusCode);
            }

            return envelope;
        }

        [SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Breaks derived clients compiled against earlier versions, which package validation does not detect.")]
        protected StringContent SerializeContent<T>(T message)
        {
            var content = new StringContent(JsonSerializer.Serialize(message, CloudflareJson.GetTypeInfo<T>()), Encoding.UTF8, ApplicationJsonMime);

            // Cloudflare does not expect a charset in the Content-Type header.
            content.Headers.ContentType!.CharSet = null;
            return content;
        }
    }
}
