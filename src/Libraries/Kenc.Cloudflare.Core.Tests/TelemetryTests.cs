namespace Kenc.Cloudflare.Core.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Kenc.Cloudflare.Core.Clients;
    using Kenc.Cloudflare.Core.Exceptions;
    using Kenc.Cloudflare.Core.Tests.Mocks;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public sealed class TelemetryTests : IDisposable
    {
        private const string Secret = "do-not-record";

        private readonly RecordingHttpMessageHandler _handler = new();

        private readonly List<Activity> _activities = [];

        private readonly List<Dictionary<string, object>> _measurements = [];

        private readonly RecordingLoggerProvider _logs = new();

        private readonly ActivitySource _testSource = new($"test-{Guid.NewGuid()}");

        private readonly ActivityListener _activityListener;

        private readonly MeterListener _meterListener = new();

        private readonly ServiceProvider _provider;

        private readonly Activity _root;

        public TelemetryTests()
        {
            var services = new ServiceCollection();
            services.AddLogging(builder => builder.AddProvider(_logs));
            services.AddCloudflareClient(options => options.UserToken = Secret).ConfigurePrimaryHttpMessageHandler(() => _handler);
            _provider = services.BuildServiceProvider();

            _activityListener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == CloudflareTelemetry.ActivitySourceName || source == _testSource,
                Sample = (ref _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = activity =>
                {
                    // Tests run in parallel and activity sources are global.
                    if (activity.Source.Name == CloudflareTelemetry.ActivitySourceName && activity.TraceId == _root?.TraceId)
                    {
                        _activities.Add(activity);
                    }
                }
            };
            ActivitySource.AddActivityListener(_activityListener);
            _root = _testSource.StartActivity("root");

            var meterFactory = _provider.GetRequiredService<IMeterFactory>();
            _meterListener.InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == CloudflareTelemetry.MeterName && instrument.Meter.Scope == meterFactory)
                {
                    instrument.Name.Should().Be("kenc.cloudflare.client.operation.duration");
                    instrument.Unit.Should().Be("s");
                    listener.EnableMeasurementEvents(instrument);
                }
            };
            _meterListener.SetMeasurementEventCallback<double>((_, _, tags, _) => _measurements.Add(tags.ToArray().ToDictionary(tag => tag.Key, tag => tag.Value)));
            _meterListener.Start();
        }

        public TestContext TestContext { get; set; }

        private ICloudflareClient Client => _provider.GetRequiredService<ICloudflareClient>();

        public void Dispose()
        {
            _root.Dispose();
            _activityListener.Dispose();
            _meterListener.Dispose();
            _testSource.Dispose();
            _provider.Dispose();
        }

        [TestMethod]
        public async Task Success_IsReportedWithoutAnError()
        {
            Activity.Current = _root;
            await Client.Zones.GetAsync(Secret, TestContext.CancellationToken);

            var activity = _activities.Should().ContainSingle().Subject;
            activity.DisplayName.Should().Be("Zones.Get");
            activity.Kind.Should().Be(ActivityKind.Internal);
            activity.Status.Should().Be(ActivityStatusCode.Unset);
            activity.TagObjects.Should().BeEmpty();
            _measurements.Should().ContainSingle().Which.Should().Equal(new Dictionary<string, object> { ["cloudflare.operation"] = "Zones.Get" });
        }

        [TestMethod]
        public async Task ApiError_ReportsStatusAndCodesButNoContent()
        {
            _handler.StatusCode = HttpStatusCode.BadRequest;
            _handler.ResponseBody = $$"""{"success":false,"errors":[{"code":1003,"message":"{{Secret}}"}]}""";
            Activity.Current = _root;

            Func<Task> act = () => Client.Zones.GetAsync(Secret, TestContext.CancellationToken);
            (await act.Should().ThrowAsync<CloudflareException>()).Which.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var activity = _activities.Should().ContainSingle().Subject;
            activity.Status.Should().Be(ActivityStatusCode.Error);
            activity.StatusDescription.Should().BeNull();
            activity.GetTagItem("error.type").Should().Be("400");
            activity.GetTagItem("cloudflare.error.code").Should().BeEquivalentTo(new[] { "1003" });
            _measurements.Single()["error.type"].Should().Be("400");
            _measurements.Single().Should().NotContainKey("cloudflare.error.code");

            var log = _logs.Messages.Should().ContainSingle(message => message.Contains("Zones.Get")).Subject;
            log.Should().Contain("400").And.Contain("1003").And.NotContain(Secret);
        }

        [TestMethod]
        public async Task NetworkError_ReportsTheExceptionType()
        {
            _handler.Exception = new HttpRequestException("offline");
            Activity.Current = _root;

            Func<Task> act = () => Client.Zones.GetAsync("zone", TestContext.CancellationToken);
            await act.Should().ThrowAsync<HttpRequestException>();

            _activities.Single().GetTagItem("error.type").Should().Be("System.Net.Http.HttpRequestException");
        }

        [TestMethod]
        public async Task CallerCancellation_IsNotAnError()
        {
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();
            Activity.Current = _root;

            Func<Task> act = () => Client.Zones.GetAsync("zone", cancellation.Token);
            await act.Should().ThrowAsync<OperationCanceledException>();

            _activities.Single().Status.Should().Be(ActivityStatusCode.Unset);
            _activities.Single().GetTagItem("error.type").Should().BeNull();
            _logs.Messages.Should().NotContain(message => message.Contains("Zones.Get"));
        }

        private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
        {
            public List<string> Messages { get; } = [];

            public ILogger CreateLogger(string categoryName) => this;

            public IDisposable BeginScope<TState>(TState state) => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    Messages.Add(formatter(state, exception));
                }
            }

            public void Dispose()
            {
            }
        }
    }
}
