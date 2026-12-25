namespace Kenc.Cloudflare.Core.Entities
{
    using System.Text.Json.Serialization;
    using Kenc.Cloudflare.Core.JsonConverters;

    public class CloudflareApiMessage
    {
        [JsonInclude]
        [JsonPropertyName("code")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string Code { get; internal set; } = string.Empty;

        [JsonInclude]
        [JsonPropertyName("message")]
        public string Message { get; internal set; } = string.Empty;
    }
}
