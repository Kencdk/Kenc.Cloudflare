namespace Kenc.Cloudflare.Core.Entities
{
    using System;
    using System.Text.Json.Serialization;
    using Kenc.Cloudflare.Core.JsonConverters;

    public class ZoneSetting : ICloudflareEntity
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>
        /// Strings are returned as-is, other values as raw JSON text.
        /// </summary>
        [JsonPropertyName("value")]
        [JsonConverter(typeof(FlexibleStringConverter))]
        public string? Value { get; set; }

        [JsonPropertyName("editable")]
        public bool Editable { get; set; }

        [JsonPropertyName("modified_on")]
        public DateTime ModifiedOn { get; set; }
    }
}
