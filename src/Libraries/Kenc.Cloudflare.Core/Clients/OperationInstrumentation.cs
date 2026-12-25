namespace Kenc.Cloudflare.Core.Clients
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Exceptions;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Logging.Abstractions;

    /// <summary>
    /// Traces, measures and logs API operations.
    /// </summary>
    /// <remarks>
    /// Records only operation names and error codes, because API messages and URLs can contain customer data.
    /// </remarks>
    internal sealed partial class OperationInstrumentation
    {
        private const string DurationInstrumentName = "kenc.cloudflare.client.operation.duration";

        private const string OperationTag = "cloudflare.operation";

        private const string ErrorCodeTag = "cloudflare.error.code";

        private const string ErrorTypeTag = "error.type";

        private static readonly string? Version = typeof(OperationInstrumentation).Assembly.GetName().Version?.ToString();

        private static readonly ActivitySource ActivitySource = new(CloudflareTelemetry.ActivitySourceName, Version);

        private static readonly Meter Meter = new(CloudflareTelemetry.MeterName, Version);

        private readonly Histogram<double> _duration;

        private readonly ILogger _logger;

        private OperationInstrumentation(Meter meter, ILogger logger)
        {
            _logger = logger;
            _duration = meter.CreateHistogram(
                DurationInstrumentName,
                unit: "s",
                description: "Duration of Cloudflare API operations.",
                tags: null,
                advice: new InstrumentAdvice<double>
                {
                    HistogramBucketBoundaries = [0.005, 0.01, 0.025, 0.05, 0.075, 0.1, 0.25, 0.5, 0.75, 1, 2.5, 5, 7.5, 10]
                });
        }

        /// <summary>
        /// Gets the instrumentation for clients created without dependency injection.
        /// </summary>
        public static OperationInstrumentation Default { get; } = new(Meter, NullLogger.Instance);

        public static OperationInstrumentation Create(IMeterFactory? meterFactory, ILogger logger)
        {
            var meter = meterFactory?.Create(new MeterOptions(CloudflareTelemetry.MeterName) { Version = Version }) ?? Meter;
            return new OperationInstrumentation(meter, logger);
        }

        public async Task<T> RunAsync<T>(string operation, Func<Task<T>> action, CancellationToken cancellationToken)
        {
            using var activity = ActivitySource.StartActivity(operation, ActivityKind.Internal);
            var stopwatch = Stopwatch.StartNew();
            string? errorType = null;
            try
            {
                return await action().ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // OpenTelemetry: intentional cancellation must not be reported as an error.
                throw;
            }
            catch (Exception exception)
            {
                errorType = GetErrorType(exception);
                activity?.SetTag(ErrorTypeTag, errorType);
                activity?.SetStatus(ActivityStatusCode.Error);

                var errorCodes = (exception as CloudflareException)?.Errors?.Select(error => error.Code).ToArray() ?? [];
                if (errorCodes.Length > 0)
                {
                    activity?.SetTag(ErrorCodeTag, errorCodes);
                }

                LogOperationFailed(_logger, operation, errorType, errorCodes);
                throw;
            }
            finally
            {
                var tags = new TagList { { OperationTag, operation } };
                if (errorType != null)
                {
                    tags.Add(ErrorTypeTag, errorType);
                }

                _duration.Record(stopwatch.Elapsed.TotalSeconds, tags);
            }
        }

        private static string GetErrorType(Exception exception)
        {
            return exception is CloudflareException { StatusCode: { } statusCode } && (int)statusCode >= 400
                ? ((int)statusCode).ToString(CultureInfo.InvariantCulture)
                : exception.GetType().FullName!;
        }

        [LoggerMessage(EventId = 1, EventName = "OperationFailed", Level = LogLevel.Warning, Message = "Cloudflare operation {Operation} failed with {ErrorType}. API error codes: {ErrorCodes}")]
        private static partial void LogOperationFailed(ILogger logger, string operation, string errorType, IReadOnlyList<string> errorCodes);
    }
}
