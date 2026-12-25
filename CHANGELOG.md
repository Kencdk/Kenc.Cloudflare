# Changelog

## 0.2.0-beta

### Changed behavior
- Responses with `success: false` throw `CloudflareException`, also when the HTTP status is 200. They used to return `null`.
- `CloudflareException.Message` describes the API errors, and `ToString()` includes the exception type and stack trace.
- Enum values this version doesn't know are read as `Unknown` instead of failing the whole response.
- Invalid options throw `OptionsValidationException`, at startup when a host is used. They used to throw `ArgumentNullException` on first use.
- With dependency injection, credentials are added by a message handler instead of `HttpClient.DefaultRequestHeaders`, and `ApiClientHandler` is no longer registered or part of the pipeline.
- `AddCloudflareClient` keeps an `ICloudflareClient` that is already registered.

### Fixed
- Creating an A record sends its `type`, and `PurgeAllFiles(id, false)` sends the value.
- Dates with an offset are sent as the correct UTC time.
- Zones with status `read-only`, CAA and other newer record types, structured record data, and settings that aren't strings can be read.
- `Zone.Account` and `CloudflareResult.Messages` are populated.
- Requests carry a valid `User-Agent` header.
- `CreateClient("Cloudflare")` no longer fails after the message handler expires, and long-running applications pick up DNS changes.
- An `Endpoint` without a trailing slash works.

### Added
- Target .NET 11, next to .NET 10 and netstandard2.1, with support for trimming and native AOT.
- `AddCloudflareClient` overloads for options delegates and for named clients.
- `IZoneClient`, `IZoneSettingsClient`, `IZoneDNSSettingsClient`, `IUserClient` and `IUserTokensClient`.
- `ListAllAsync` and `ListAllTokensAsync`, which request further pages as needed.
- Traces, metrics and structured logs per API operation; see `CloudflareTelemetry`.
- `CloudflareException.StatusCode` and `CloudflareClientOptions.Endpoint` defaulting to the v4 API.
