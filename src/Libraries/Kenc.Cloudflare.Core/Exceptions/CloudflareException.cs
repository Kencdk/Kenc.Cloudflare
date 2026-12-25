namespace Kenc.Cloudflare.Core.Exceptions
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;

    /// <summary>
    /// Exception wrapping errors from the Cloudflare API.
    /// </summary>
    public class CloudflareException : Exception
    {
        /// <summary>
        /// Gets a list of <see cref="CloudflareApiError"/> returned from the API.
        /// </summary>
        public IList<CloudflareApiError> Errors { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="CloudflareException"/> class.
        /// </summary>
        /// <param name="errors">List of errors returned by the Cloudflare API.</param>
        public CloudflareException(IList<CloudflareApiError> errors) : base(CreateMessage(errors))
        {
            Errors = errors;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CloudflareException"/> class.
        /// </summary>
        /// <param name="errors">List of errors returned by the Cloudflare API.</param>
        /// <param name="statusCode">HTTP status code of the response.</param>
        public CloudflareException(IList<CloudflareApiError> errors, HttpStatusCode statusCode) : this(errors)
        {
            StatusCode = statusCode;
        }

        /// <summary>
        /// Gets the HTTP status code of the response, if known.
        /// </summary>
        public HttpStatusCode? StatusCode { get; }

        private static string CreateMessage(IList<CloudflareApiError> errors)
        {
            return errors is { Count: > 0 }
                ? $"The Cloudflare API returned an error. {string.Join("; ", errors.Select(error => $"{error.Code}: {error.Message}"))}"
                : "The Cloudflare API returned an error.";
        }
    }
}
