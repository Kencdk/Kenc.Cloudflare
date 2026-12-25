namespace Kenc.Cloudflare.Core.Tests
{
    using System;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Kenc.Cloudflare.Core.Clients;
    using Kenc.Cloudflare.Core.Clients.EntityClients;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Kenc.Cloudflare.Core.Entities;
    using Kenc.Cloudflare.Core.Exceptions;
    using Kenc.Cloudflare.Core.Tests.Mocks;
    using Microsoft.Extensions.Options;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Pins the JSON and headers exchanged with the API, using payload shapes the live API produces.
    /// </summary>
    [TestClass]
    public class WireFormatTests
    {
        private readonly RecordingHttpMessageHandler _handler = new();

        private readonly ZoneClient _zones;

        private readonly UserClient _user;

        public WireFormatTests()
        {
            var httpClient = new HttpClient(_handler);
            _zones = new ZoneClient(httpClient, Global.BaseUri);
            _user = new UserClient(httpClient, Global.BaseUri);
        }

        public TestContext TestContext { get; set; }

        [TestMethod]
        public async Task CreateRecord_SendsTypeForARecords()
        {
            await _zones.DNSSettings.CreateRecordAsync("zone", "www", DNSRecordType.A, "192.0.2.1", cancellationToken: TestContext.CancellationToken);
            _handler.LastBody.Should().Be("""{"name":"www","type":"A","content":"192.0.2.1"}""");
        }

        [TestMethod]
        public async Task PurgeAllFiles_SendsFalse()
        {
            await _zones.PurgeAllFiles("zone", false, TestContext.CancellationToken);
            _handler.LastBody.Should().Be("""{"purge_everything":false}""");
        }

        [TestMethod]
        public async Task PatchZone_SendsOnlyThePlanId()
        {
            await _zones.PatchZoneAsync("zone", planId: "plan", cancellationToken: TestContext.CancellationToken);
            _handler.LastBody.Should().Be("""{"plan":{"id":"plan"}}""");
        }

        [TestMethod]
        public async Task CreateZone_DoesNotSendAccountSettingsValues()
        {
            await _zones.CreateAsync("example.invalid", new Account { Id = "id", Name = "name" }, TestContext.CancellationToken);
            _handler.LastBody.Should().NotContain("enforce_twofactor");
        }

        [TestMethod]
        public async Task CreateToken_DoesNotSendStatus()
        {
            await _user.UserTokenClient.CreateTokenAsync("name", [], null, null, cancellationToken: TestContext.CancellationToken);
            _handler.LastBody.Should().NotContain("status");
        }

        [TestMethod]
        public async Task UpdateToken_SendsUtcDatesAndApiEnumNames()
        {
            var expiresOn = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.FromHours(2));
            await _user.UserTokenClient.UpdateTokenAsync("id", expiresOn: expiresOn, status: UserTokenStatus.Disabled, cancellationToken: TestContext.CancellationToken);
            _handler.LastBody.Should().Be("""{"status":"disabled","expires_on":"2026-01-01T10:00:00Z"}""");
        }

        [TestMethod]
        [DataRow("active", ZoneStatus.Active)]
        [DataRow("read-only", ZoneStatus.ReadOnly)]
        [DataRow("something-new", ZoneStatus.Unknown)]
        public async Task GetZone_ReadsStatus(string wireValue, ZoneStatus expected)
        {
            _handler.ResponseBody = RecordingHttpMessageHandler.Envelope($$"""{"status":"{{wireValue}}"}""");
            var zone = await _zones.GetAsync("zone", TestContext.CancellationToken);
            zone.Status.Should().Be(expected);
        }

        [TestMethod]
        public async Task GetZone_ReadsAccount()
        {
            _handler.ResponseBody = RecordingHttpMessageHandler.Envelope("""{"account":{"id":"abc"}}""");
            var zone = await _zones.GetAsync("zone", TestContext.CancellationToken);
            zone.Account.Id.Should().Be("abc");
        }

        [TestMethod]
        [DataRow("A", DNSRecordType.A)]
        [DataRow("CAA", DNSRecordType.CAA)]
        [DataRow("URI", DNSRecordType.URI)]
        [DataRow("NEWTYPE", DNSRecordType.Unknown)]
        public async Task GetRecord_ReadsType(string wireValue, DNSRecordType expected)
        {
            _handler.ResponseBody = RecordingHttpMessageHandler.Envelope($$"""{"type":"{{wireValue}}"}""");
            var record = await _zones.DNSSettings.GetAsync("zone", "record", TestContext.CancellationToken);
            record.Type.Should().Be(expected);
        }

        [TestMethod]
        public void DNSRecordType_KeepsPublishedNumericValues()
        {
            ((int)DNSRecordType.A).Should().Be(0);
            ((int)DNSRecordType.URIReadOnly).Should().Be(16);
        }

        [TestMethod]
        public async Task GetRecord_ReadsStructuredData()
        {
            _handler.ResponseBody = RecordingHttpMessageHandler.Envelope("""{"type":"SRV","data":{"port":1}}""");
            var record = await _zones.DNSSettings.GetAsync("zone", "record", TestContext.CancellationToken);
            record.Data.Should().Be("""{"port":1}""");
        }

        [TestMethod]
        [DataRow("\"on\"", "on")]
        [DataRow("14400", "14400")]
        [DataRow("true", "true")]
        [DataRow("null", null)]
        [DataRow("{\"css\":\"on\"}", "{\"css\":\"on\"}")]
        [DataRow("[\"a\"]", "[\"a\"]")]
        public async Task GetSetting_ReadsAnyValueKind(string wireValue, string expected)
        {
            _handler.ResponseBody = RecordingHttpMessageHandler.Envelope($$"""{"value":{{wireValue}}}""");
            var setting = await _zones.Settings.GetAsync("zone", "setting", TestContext.CancellationToken);
            setting.Value.Should().Be(expected);
        }

        [TestMethod]
        public void Messages_AreDeserialized()
        {
            var result = JsonSerializer.Deserialize<CloudflareResult>("""{"messages":[{"code":5,"message":"hi"}]}""");
            result.Messages[0].Code.Should().Be("5");
            result.Messages[0].Message.Should().Be("hi");
        }

        [TestMethod]
        public async Task UnsuccessfulEnvelopeWithOkStatus_Throws()
        {
            _handler.ResponseBody = """{"success":false,"errors":[{"code":1,"message":"boom"}],"result":null}""";
            Func<Task> act = () => _zones.GetAsync("zone", TestContext.CancellationToken);

            var exception = (await act.Should().ThrowAsync<CloudflareException>()).Which;
            exception.Errors[0].Code.Should().Be("1");
            exception.Message.Should().Contain("1: boom");
        }

        [TestMethod]
        public async Task UnsuccessfulEnvelopeWithoutErrors_StillReportsAnError()
        {
            _handler.ResponseBody = """{"success":false,"errors":[],"result":null}""";
            Func<Task> act = () => _zones.GetAsync("zone", TestContext.CancellationToken);
            (await act.Should().ThrowAsync<CloudflareException>()).Which.Errors.Should().ContainSingle();
        }

        [TestMethod]
        public async Task Requests_IdentifyTheLibraryWithAUserAgent()
        {
            var options = Options.Create(new CloudflareClientOptions { Endpoint = Global.BaseUri, UserToken = "token" });
            var client = new CloudflareClient(new FakeHttpClientFactory(_handler), options);
            await client.Zones.GetAsync("zone", TestContext.CancellationToken);

            var headers = _handler.Requests.Single().Headers;
            headers.GetValues("User-Agent").First().Should().StartWith("Kenc.Cloudflare/");
            headers.Contains("UserAgent").Should().BeFalse();
            headers.Contains("ContentType").Should().BeFalse();
        }
    }
}
