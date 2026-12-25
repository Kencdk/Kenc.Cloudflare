# Kenc.Cloudflare
![Build Status](https://dev.azure.com/kenc/Cloudflare/_apis/build/status/Kencdk.Kenc.Cloudflare?branchName=main)
[![Feature Requests](https://img.shields.io/github/issues/Kencdk/Kenc.Cloudflare/feature-request.svg)](https://github.com/Kencdk/Kenc.Cloudflare/issues?q=is%3Aopen+is%3Aissue+label%3Afeature-request+sort%3Areactions-%2B1-desc)
[![Bugs](https://img.shields.io/github/issues/Kencdk/Kenc.Cloudflare/bug.svg)](https://github.com/Kencdk/Kenc.Cloudflare/issues?utf8=✓&q=is%3Aissue+is%3Aopen+label%3Abug)
[![NuGet](https://img.shields.io/nuget/v/Kenc.Cloudflare.svg)](https://www.nuget.org/packages/Kenc.Cloudflare/)

Free and open implementation of the Cloudflare API protocol v4 in C# for .NET, allowing cross-platform automated interaction with Cloudflare.

# Getting Started #
Install the [NuGet] package.


Add configuration, with either an API token:
````JSON
{
  "Cloudflare": {
    "UserToken": "<your api token here>"
  }
}
````
or `ApiKey` and `Username`. `Endpoint` is optional and defaults to `https://api.cloudflare.com/client/v4/`.

Register with dependency injection:
````C#
services.AddCloudflareClient(configuration.GetSection("Cloudflare"));
````
Invalid options stop the host at startup. Changed credentials apply without a restart when the configuration source supports reloading.

Inject `ICloudflareClient`, or only the part you need: `IZoneClient`, `IZoneSettingsClient`, `IZoneDNSSettingsClient`, `IUserClient` or `IUserTokensClient`.
````C#
public class ZoneLookup(IZoneClient zones)
{
    public async Task<Zone?> FindAsync(string domain, CancellationToken cancellationToken)
    {
        var matches = await zones.ListAsync(domain, cancellationToken: cancellationToken);
        return matches.FirstOrDefault();
    }
}
````

_Not using dependency injection?_ Create a `CloudflareClient` with an `IHttpClientFactory` and `Options.Create(new CloudflareClientOptions { ... })`.

### Working with DNS records
Zones are identified by their id, not their domain name.
````C#
try
{
    var record = await client.Zones.DNSSettings.CreateRecordAsync(zone.Id, "_dummyrecord", DNSRecordType.TXT, "TXT record entry value", 3600);
}
catch (CloudflareException exception) when (exception.Errors[0].Code == "81057")
{
    // The record already exists.
}
````
List everything without handling pages yourself:
````C#
await foreach (var record in client.Zones.DNSSettings.ListAllAsync(zone.Id))
{
    Console.WriteLine($"{record.Type} {record.Name}");
}
````

### Several accounts
Named clients are registered as keyed services:
````C#
services.AddCloudflareClient("production", configuration.GetSection("Cloudflare:Production"));
services.AddCloudflareClient("staging", configuration.GetSection("Cloudflare:Staging"));

public class Deployment([FromKeyedServices("production")] ICloudflareClient cloudflare);
````

### Retries
The library doesn't retry by itself. To add retries, use [Microsoft.Extensions.Http.Resilience](https://www.nuget.org/packages/Microsoft.Extensions.Http.Resilience), and keep them away from requests that aren't safe to repeat:
````C#
services.AddCloudflareClient(options => options.UserToken = token)
    .AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods());
````

### OpenTelemetry
````C#
services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(CloudflareTelemetry.ActivitySourceName))
    .WithMetrics(metrics => metrics.AddMeter(CloudflareTelemetry.MeterName));
````
Each API operation, such as `Zones.List`, produces a span and a measurement of `kenc.cloudflare.client.operation.duration`. Failures carry `error.type`, and spans also carry `cloudflare.error.code`. Credentials, record contents and API messages are never recorded. The HTTP requests themselves are reported by .NET's own `System.Net.Http` instrumentation, whose URLs contain zone ids.

## Feedback

* Request a new feature using [GitHub Issues][].
* File a bug in [GitHub Issues][].
* [Tweet](https://twitter.com/kenmandk) or [Mastodon](https://defcon.social/@Kencdk) with any other feedback.

## Related Projects

[Kenc.AcmeLib](https://github.com/kencdk/kenc.acmelib) Library for interacting with ACME-based certificate providers, incl. LetsEncrypt.

## License

Licensed under the [MIT](LICENSE) License.

[GitHub Issues]: https://github.com/Kencdk/Kenc.Cloudflare/issues
[NuGet]: https://www.nuget.org/packages/Kenc.Cloudflare/ "Kenc.Cloudflare NuGet package"