namespace Kenc.Cloudflare.Core.JsonConverters
{
    using System.Diagnostics.CodeAnalysis;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Text.Json.Serialization.Metadata;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.PayloadEntities;
    using Kenc.Cloudflare.Core.Payloads;

    /// <summary>
    /// JSON settings shared by all clients.
    /// </summary>
    internal static class CloudflareJson
    {
        private static readonly JsonSerializerOptions Options = CreateOptions();

        public static JsonTypeInfo<T> GetTypeInfo<T>()
        {
            return (JsonTypeInfo<T>)Options.GetTypeInfo(typeof(T));
        }

        private static JsonSerializerOptions CreateOptions()
        {
            var options = new JsonSerializerOptions
            {
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                TypeInfoResolver = CloudflareJsonContext.Default,
                Converters =
                {
                    new DateTimeConverter(),
                    new DateTimeOffsetConverter(),
                    new NullableDateTimeConverter(),
                    new NullableDateTimeOffsetConverter(),
                    new DNSRecordTypeConverter(),
                    new ZoneStatusConverter(),
                    new UserTokenStatusConverter()
                }
            };

            if (JsonSerializer.IsReflectionEnabledByDefault)
            {
                AddReflectionFallback(options);
            }

            options.MakeReadOnly();
            return options;
        }

        /// <summary>
        /// Supports entity clients outside this library that use their own types.
        /// </summary>
#if NET
        [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Only called when the application enables reflection-based serialization.")]
        [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Only called when the application enables reflection-based serialization.")]
#endif
        private static void AddReflectionFallback(JsonSerializerOptions options)
        {
            options.Converters.Add(new JsonStringEnumConverter());
            options.TypeInfoResolverChain.Add(new DefaultJsonTypeInfoResolver());
        }
    }

    [JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]
    [JsonSerializable(typeof(CloudflareResult))]
    [JsonSerializable(typeof(CloudflareResult<Zone>), TypeInfoPropertyName = "ResultZone")]
    [JsonSerializable(typeof(CloudflareResult<EntityList<Zone>>), TypeInfoPropertyName = "ResultListOfZone")]
    [JsonSerializable(typeof(CloudflareResult<DNSRecord>), TypeInfoPropertyName = "ResultDNSRecord")]
    [JsonSerializable(typeof(CloudflareResult<EntityList<DNSRecord>>), TypeInfoPropertyName = "ResultListOfDNSRecord")]
    [JsonSerializable(typeof(CloudflareResult<ZoneSetting>), TypeInfoPropertyName = "ResultZoneSetting")]
    [JsonSerializable(typeof(CloudflareResult<EntityList<ZoneSetting>>), TypeInfoPropertyName = "ResultListOfZoneSetting")]
    [JsonSerializable(typeof(CloudflareResult<User>), TypeInfoPropertyName = "ResultUser")]
    [JsonSerializable(typeof(CloudflareResult<UserToken>), TypeInfoPropertyName = "ResultUserToken")]
    [JsonSerializable(typeof(CloudflareResult<EntityList<UserToken>>), TypeInfoPropertyName = "ResultListOfUserToken")]
    [JsonSerializable(typeof(CloudflareResult<TestUserTokenResult>), TypeInfoPropertyName = "ResultTestUserTokenResult")]
    [JsonSerializable(typeof(CloudflareResult<IdResult>), TypeInfoPropertyName = "ResultIdResult")]
    [JsonSerializable(typeof(CloudflareResult<string>), TypeInfoPropertyName = "ResultString")]
    [JsonSerializable(typeof(CreateZonePayload))]
    [JsonSerializable(typeof(UpdateZonePayload))]
    [JsonSerializable(typeof(PurgeCachePayload))]
    [JsonSerializable(typeof(PurgeFilesByTagsOrHostsPayload))]
    [JsonSerializable(typeof(CreateDNSRecord))]
    [JsonSerializable(typeof(UpdateDNSRecord))]
    [JsonSerializable(typeof(UpdateUserPayload))]
    [JsonSerializable(typeof(UpdateUserTokenPayload))]
    [JsonSerializable(typeof(UserToken))]
    internal sealed partial class CloudflareJsonContext : JsonSerializerContext
    {
    }
}
