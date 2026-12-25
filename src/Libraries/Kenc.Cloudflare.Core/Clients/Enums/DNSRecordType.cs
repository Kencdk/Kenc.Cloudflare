namespace Kenc.Cloudflare.Core.Clients.Enums
{
    using System.Runtime.Serialization;
    using System.Text.Json.Serialization;
    using Kenc.Cloudflare.Core.JsonConverters;

    [JsonConverter(typeof(DNSRecordTypeConverter))]
    public enum DNSRecordType
    {
        A, AAAA, CNAME, TXT, SRV, LOC, MX, NS, SPF, CERT, DNSKEY, DS, NAPTR, SMIMEA, SSHFP, TLSA,
        [EnumMember(Value = "URI read only")]
        URIReadOnly,
        CAA, HTTPS, OPENPGPKEY, PTR, SVCB, URI,
        /// <summary>
        /// A value this version of the library doesn't recognize.
        /// </summary>
        Unknown
    }
}
