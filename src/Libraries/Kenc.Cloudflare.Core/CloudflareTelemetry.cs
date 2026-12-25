namespace Kenc.Cloudflare.Core
{
    /// <summary>
    /// Names to subscribe to in order to collect telemetry from this library, e.g. with OpenTelemetry's <c>AddSource</c> and <c>AddMeter</c>.
    /// </summary>
    public static class CloudflareTelemetry
    {
        /// <summary>
        /// Name of the <see cref="System.Diagnostics.ActivitySource"/> with one activity per API operation.
        /// </summary>
        public const string ActivitySourceName = "Kenc.Cloudflare";

        /// <summary>
        /// Name of the <see cref="System.Diagnostics.Metrics.Meter"/> measuring API operations.
        /// </summary>
        public const string MeterName = "Kenc.Cloudflare";
    }
}
