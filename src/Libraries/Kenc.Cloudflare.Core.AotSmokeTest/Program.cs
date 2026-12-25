namespace Kenc.Cloudflare.Core.AotSmokeTest
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Kenc.Cloudflare.Core.Clients;
    using Kenc.Cloudflare.Core.Clients.Enums;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;

    /// <summary>
    /// Proves that the library works when compiled ahead of time, without reflection-based serialization. Doesn't use the network.
    /// </summary>
    internal static class Program
    {
        private static async Task<int> Main()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["UserToken"] = "token" })
                .Build();

            var services = new ServiceCollection();
            services.AddCloudflareClient(configuration);
            services.AddHttpClient("Cloudflare").ConfigurePrimaryHttpMessageHandler(() => new EchoHandler());
            await using var provider = services.BuildServiceProvider();
            var client = provider.GetRequiredService<ICloudflareClient>();

            var record = await client.ZoneDNSSettingsClient.CreateRecordAsync("zone", "www", DNSRecordType.A, "192.0.2.1");
            var succeeded = record is { Name: "www", Type: DNSRecordType.A, Content: "192.0.2.1" };
            Console.WriteLine(succeeded ? "Succeeded" : "Failed");
            return succeeded ? 0 : 1;
        }

        private sealed class EchoHandler : HttpMessageHandler
        {
            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                if (request.Headers.Authorization?.Parameter != "token")
                {
                    throw new InvalidOperationException("The configured token wasn't sent.");
                }

                var body = await request.Content!.ReadAsStringAsync(cancellationToken);
                return new HttpResponseMessage
                {
                    Content = new StringContent($$"""{"success":true,"result":{{body}}}""", Encoding.UTF8, "application/json")
                };
            }
        }
    }
}
