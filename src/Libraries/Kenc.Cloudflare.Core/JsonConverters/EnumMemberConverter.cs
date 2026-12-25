namespace Kenc.Cloudflare.Core.JsonConverters
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Kenc.Cloudflare.Core.Helpers;

    /// <summary>
    /// Converts enums using their <see cref="System.Runtime.Serialization.EnumMemberAttribute"/> names.
    /// Values the API adds later are read as a fallback instead of failing the whole response.
    /// </summary>
    internal abstract class EnumMemberConverter<T> : JsonConverter<T> where T : struct, Enum
    {
        private static readonly Dictionary<string, T> ValuesByName = CreateValuesByName();

        private readonly T _fallback;

        protected EnumMemberConverter(T fallback)
        {
            _fallback = fallback;
        }

        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number)
            {
                var value = (T)Enum.ToObject(typeof(T), reader.GetInt32());
                return ValuesByName.ContainsValue(value) ? value : _fallback;
            }

            return ValuesByName.TryGetValue(reader.GetString() ?? string.Empty, out var result) ? result : _fallback;
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ConvertToString());
        }

        private static Dictionary<string, T> CreateValuesByName()
        {
#if NET
            var values = Enum.GetValues<T>();
#else
            var values = (T[])Enum.GetValues(typeof(T));
#endif
            var valuesByName = new Dictionary<string, T>(StringComparer.OrdinalIgnoreCase);
            foreach (var value in values)
            {
                valuesByName[value.ConvertToString()] = value;
            }

            return valuesByName;
        }
    }

    internal sealed class DNSRecordTypeConverter : EnumMemberConverter<Clients.Enums.DNSRecordType>
    {
        public DNSRecordTypeConverter() : base(Clients.Enums.DNSRecordType.Unknown)
        {
        }
    }

    internal sealed class ZoneStatusConverter : EnumMemberConverter<Clients.Enums.ZoneStatus>
    {
        public ZoneStatusConverter() : base(Clients.Enums.ZoneStatus.Unknown)
        {
        }
    }

    internal sealed class UserTokenStatusConverter : EnumMemberConverter<Entities.UserTokenStatus>
    {
        public UserTokenStatusConverter() : base(Entities.UserTokenStatus.Unknown)
        {
        }
    }
}
