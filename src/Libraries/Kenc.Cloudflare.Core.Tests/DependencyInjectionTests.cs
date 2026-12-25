namespace Kenc.Cloudflare.Core.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Kenc.Cloudflare.Core.Clients;
    using Kenc.Cloudflare.Core.Clients.EntityClients;
    using Kenc.Cloudflare.Core.Tests.Mocks;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Http;
    using Microsoft.Extensions.Options;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    [TestClass]
    public class DependencyInjectionTests
    {
        private readonly RecordingHttpMessageHandler _handler = new();

        public TestContext TestContext { get; set; }

        [TestMethod]
        public async Task HandlerExpiry_DoesNotBreakLaterRequests()
        {
            var services = new ServiceCollection();
            services.AddCloudflareClient(options => options.UserToken = "token")
                .ConfigurePrimaryHttpMessageHandler(() => _handler)
                .SetHandlerLifetime(TimeSpan.FromSeconds(1));
            await using var provider = services.BuildServiceProvider();
            var client = provider.GetRequiredService<ICloudflareClient>();

            await client.Zones.GetAsync("zone", TestContext.CancellationToken);
            await Task.Delay(TimeSpan.FromSeconds(2.5), TestContext.CancellationToken);
            await client.Zones.GetAsync("zone", TestContext.CancellationToken);

            _handler.Requests.Should().HaveCount(2);
        }

        [TestMethod]
        public async Task Configuration_IsBoundAndRotatedTokensApplyWithoutRestart()
        {
            var configuration = Configuration(("UserToken", "first"), ("Endpoint", "https://api.cloudflare.test/client/v4"));
            var services = new ServiceCollection();
            services.AddCloudflareClient(configuration).Should().BeSameAs(services);
            services.AddHttpClient("Cloudflare").ConfigurePrimaryHttpMessageHandler(() => _handler);
            await using var provider = services.BuildServiceProvider();
            var client = provider.GetRequiredService<ICloudflareClient>();

            await client.Zones.GetAsync("zone", TestContext.CancellationToken);
            configuration["UserToken"] = "second";
            configuration.Reload();
            await client.Zones.GetAsync("zone", TestContext.CancellationToken);

            _handler.Requests.Select(request => request.Headers.Authorization.ToString()).Should().Equal("Bearer first", "Bearer second");
            _handler.Requests[0].RequestUri.Should().Be("https://api.cloudflare.test/client/v4/zones/zone");
            _handler.Requests[0].Headers.UserAgent.ToString().Should().StartWith("Kenc.Cloudflare/");
        }

        [TestMethod]
        public async Task ApiKey_IsSentWithUsername()
        {
            await using var provider = Build(options => (options.ApiKey, options.Username) = ("key", "user"));
            await provider.GetRequiredService<IZoneClient>().GetAsync("zone", TestContext.CancellationToken);

            var headers = _handler.Requests.Single().Headers;
            headers.GetValues("X-Auth-Key").Should().Equal("key");
            headers.GetValues("X-Auth-Email").Should().Equal("user");
            headers.Authorization.Should().BeNull();
        }

        [TestMethod]
        public async Task VerifyToken_UsesTheSuppliedToken()
        {
            await using var provider = Build(options => options.UserToken = "configured");
            await provider.GetRequiredService<IUserTokensClient>().VerifyTokenAsync("supplied", TestContext.CancellationToken);
            _handler.Requests.Single().Headers.Authorization.ToString().Should().Be("Bearer supplied");
        }

        [TestMethod]
        public async Task Endpoint_DefaultsToTheV4Api()
        {
            await using var provider = Build(options => options.UserToken = "token");
            await provider.GetRequiredService<IUserClient>().GetUserAsync(TestContext.CancellationToken);
            _handler.Requests.Single().RequestUri.Should().Be("https://api.cloudflare.com/client/v4/user");
        }

        [TestMethod]
        public void InvalidOptions_FailWithAnExplanation()
        {
            using var provider = Build(options => options.ApiKey = "key without username");
            Action act = () => provider.GetRequiredService<ICloudflareClient>();
            act.Should().Throw<OptionsValidationException>().WithMessage("*UserToken*ApiKey*Username*");
        }

        [TestMethod]
        public void InvalidOptions_FailAtStartup()
        {
            using var provider = Build(options => options.Endpoint = null);
#pragma warning disable SYSLIB0066 // net10.0 has no replacement yet.
            Action act = () => provider.GetRequiredService<IStartupValidator>().Validate();
#pragma warning restore SYSLIB0066
            act.Should().Throw<OptionsValidationException>().Which.Failures.Should().HaveCount(2);
        }

        [TestMethod]
        public async Task NamedClients_UseTheirOwnCredentials()
        {
            var services = new ServiceCollection();
            services.AddCloudflareClient("a", options => options.UserToken = "token-a").ConfigurePrimaryHttpMessageHandler(() => _handler);
            services.AddCloudflareClient("b", Configuration(("UserToken", "token-b"))).ConfigurePrimaryHttpMessageHandler(() => _handler);
            await using var provider = services.BuildServiceProvider();

            await provider.GetRequiredKeyedService<ICloudflareClient>("a").Zones.GetAsync("zone", TestContext.CancellationToken);
            await provider.GetRequiredKeyedService<IZoneClient>("b").GetAsync("zone", TestContext.CancellationToken);

            _handler.Requests.Select(request => request.Headers.Authorization.ToString()).Should().Equal("Bearer token-a", "Bearer token-b");
            provider.GetService<ICloudflareClient>().Should().BeNull();
        }

        [TestMethod]
        public void RepeatedCalls_RegisterOnce()
        {
            var services = new ServiceCollection();
            services.AddCloudflareClient(options => options.UserToken = "first");
            var handlerRegistrations = services.Count(IsHttpClientConfiguration);
            services.AddCloudflareClient(options => options.UserToken = "second");

            services.Count(IsHttpClientConfiguration).Should().Be(handlerRegistrations);
            services.Should().ContainSingle(service => service.ServiceType == typeof(ICloudflareClient));

            static bool IsHttpClientConfiguration(ServiceDescriptor service)
            {
                return service.ServiceType == typeof(IConfigureOptions<HttpClientFactoryOptions>);
            }
        }

        [TestMethod]
        public void EntityClients_AreTheSameInstancesAsOnTheClient()
        {
            using var provider = Build(options => options.UserToken = "token");
            var client = provider.GetRequiredService<ICloudflareClient>();

            provider.GetRequiredService<IZoneClient>().Should().BeSameAs(client.Zones);
            provider.GetRequiredService<IZoneSettingsClient>().Should().BeSameAs(client.Zones.Settings);
            provider.GetRequiredService<IZoneDNSSettingsClient>().Should().BeSameAs(client.ZoneDNSSettingsClient);
            provider.GetRequiredService<IUserClient>().Should().BeSameAs(client.UserClient);
            provider.GetRequiredService<IUserTokensClient>().Should().BeSameAs(client.UserClient.UserTokenClient);
        }

        private static IConfigurationRoot Configuration(params (string Key, string Value)[] settings)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Key, setting.Value)))
                .Build();
        }

        private ServiceProvider Build(Action<CloudflareClientOptions> configureOptions)
        {
            var services = new ServiceCollection();
            services.AddCloudflareClient(configureOptions).ConfigurePrimaryHttpMessageHandler(() => _handler);
            return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        }
    }
}
