namespace Kenc.Cloudflare.Core.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Kenc.Cloudflare.Core.Clients;
    using Kenc.Cloudflare.Core.Clients.EntityClients;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.Exceptions;
    using Kenc.Cloudflare.Core.Tests.Mocks;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public class PagingAndPipelineTests
    {
        private readonly RecordingHttpMessageHandler _handler = new();

        public TestContext TestContext { get; set; }

        [TestMethod]
        public async Task ListAll_RequestsEveryPage()
        {
            _handler.Responder = request =>
            {
                var page = request.RequestUri.Query.Contains("page=2&") ? 2 : 1;
                return $$"""{"success":true,"result":[{"id":"{{page}}"}],"result_info":{"total_pages":2} }""";
            };
            var client = new ZoneClient(new HttpClient(_handler), Global.BaseUri);

            var ids = new List<string>();
            await foreach (var zone in client.ListAllAsync(status: ZoneStatus.Active, cancellationToken: TestContext.CancellationToken))
            {
                ids.Add(zone.Id);
            }

            ids.Should().Equal("1", "2");
            _handler.Requests.Select(request => request.RequestUri.Query).Should().Equal("?status=active&page=1&per_page=50", "?status=active&page=2&per_page=50");
        }

        [TestMethod]
        public async Task ListAll_StopsAtAShortPageWithoutPageInformation()
        {
            _handler.ResponseBody = RecordingHttpMessageHandler.Envelope("""[{"id":"1"}]""");
            var client = new ZoneClient(new HttpClient(_handler), Global.BaseUri);

            await foreach (var _ in client.DNSSettings.ListAllAsync("zone", cancellationToken: TestContext.CancellationToken))
            {
            }

            _handler.Requests.Should().ContainSingle();
        }

        [TestMethod]
        public async Task ListAll_HonorsWithCancellation()
        {
            _handler.ResponseBody = """{"success":true,"result":[{"id":"1"}],"result_info":{"total_pages":100}}""";
            var client = new UserTokensClient(new HttpClient(_handler), Global.BaseUri);
            using var cancellation = new CancellationTokenSource();

            Func<Task> act = async () =>
            {
                await foreach (var _ in client.ListAllTokensAsync(cancellationToken: TestContext.CancellationToken).WithCancellation(cancellation.Token))
                {
                    await cancellation.CancelAsync();
                }
            };

            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        [TestMethod]
        public async Task ErrorResponses_AreVisibleToOuterHandlers()
        {
            _handler.StatusCode = HttpStatusCode.TooManyRequests;
            _handler.ResponseBody = string.Empty;
            var observer = new StatusObserver();
            var services = new ServiceCollection();
            services.ConfigureHttpClientDefaults(builder => builder.AddHttpMessageHandler(() => observer));
            services.AddCloudflareClient(options => options.UserToken = "token").ConfigurePrimaryHttpMessageHandler(() => _handler);
            await using var provider = services.BuildServiceProvider();

            Func<Task> act = () => provider.GetRequiredService<ICloudflareClient>().Zones.GetAsync("zone", TestContext.CancellationToken);

            (await act.Should().ThrowAsync<CloudflareException>()).Which.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
            observer.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        }

        [TestMethod]
        public async Task Requests_HaveNoCharset()
        {
            var client = new ZoneClient(new HttpClient(_handler), Global.BaseUri);
            await client.PurgeAllFiles("zone", true, TestContext.CancellationToken);
            _handler.LastContentType.Should().Be("application/json");
        }

        [TestMethod]
        public async Task CustomEntityClients_CanUseTheirOwnTypes()
        {
            _handler.ResponseBody = RecordingHttpMessageHandler.Envelope("""{"name":"custom","day":"Friday"}""");
            var result = await new CustomClient(new HttpClient(_handler)).GetAsync(TestContext.CancellationToken);
            result.Should().Be(new CustomEntity("custom", DayOfWeek.Friday));
        }

        private sealed record CustomEntity(
            [property: System.Text.Json.Serialization.JsonPropertyName("name")] string Name,
            [property: System.Text.Json.Serialization.JsonPropertyName("day")] DayOfWeek Day) : ICloudflareEntity;

        private sealed class CustomClient : CloudflareEntityClient
        {
            public CustomClient(HttpClient httpClient) : base(httpClient)
            {
            }

            public Task<CustomEntity> GetAsync(CancellationToken cancellationToken)
            {
                return GetAsync<CustomEntity>(Global.BaseUri, cancellationToken);
            }
        }

        private sealed class StatusObserver : DelegatingHandler
        {
            public HttpStatusCode? StatusCode { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var response = await base.SendAsync(request, cancellationToken);
                StatusCode = response.StatusCode;
                return response;
            }
        }
    }
}
