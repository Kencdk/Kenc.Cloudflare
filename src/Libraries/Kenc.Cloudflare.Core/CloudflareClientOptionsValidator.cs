namespace Kenc.Cloudflare.Core
{
    using System.Collections.Generic;
    using Microsoft.Extensions.Options;

    /// <summary>
    /// Requires an absolute endpoint and one complete set of credentials.
    /// </summary>
    internal sealed class CloudflareClientOptionsValidator : IValidateOptions<CloudflareClientOptions>
    {
        public ValidateOptionsResult Validate(string? name, CloudflareClientOptions options)
        {
            var failures = new List<string>();
            if (options.Endpoint is not { IsAbsoluteUri: true })
            {
                failures.Add($"{nameof(CloudflareClientOptions)}.{nameof(options.Endpoint)} must be an absolute URI.");
            }

            if (string.IsNullOrEmpty(options.UserToken) && (string.IsNullOrEmpty(options.ApiKey) || string.IsNullOrEmpty(options.Username)))
            {
                failures.Add($"{nameof(CloudflareClientOptions)} must specify either {nameof(options.UserToken)}, or both {nameof(options.ApiKey)} and {nameof(options.Username)}.");
            }

            return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
        }
    }
}
