namespace Kenc.Cloudflare.Core.Exceptions
{
    using System.Globalization;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.JsonConverters;

    internal static class CloudflareErrorReader
    {
        /// <summary>
        /// Creates the exception for a response with an unsuccessful status code.
        /// </summary>
        public static async Task<CloudflareException> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
#if NET
            var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
#else
            cancellationToken.ThrowIfCancellationRequested();
            var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
#endif
            CloudflareResult? result = null;
            try
            {
                result = JsonSerializer.Deserialize(content, CloudflareJson.GetTypeInfo<CloudflareResult>());
            }
            catch (JsonException)
            {
                // Proxies in front of the API answer with e.g. HTML, so report the status code below instead.
            }

            if (result?.Errors is { Count: > 0 })
            {
                return new CloudflareException(result.Errors, response.StatusCode);
            }

            var message = string.IsNullOrWhiteSpace(content) ? response.ReasonPhrase ?? response.StatusCode.ToString() : content;
            return new CloudflareException([new CloudflareApiError(((int)response.StatusCode).ToString(CultureInfo.InvariantCulture), message)], response.StatusCode);
        }
    }
}
