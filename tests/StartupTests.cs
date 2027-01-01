// Copyright (c) Cingulara LLC 2025 and Tutela LLC 2025. All rights reserved.
// Licensed under the GNU GENERAL PUBLIC LICENSE Version 3, 29 June 2007 license. See LICENSE file in the project root for full license information.
using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using openrmf_audit_api;
using Xunit;

namespace tests
{
    public class StartupTests
    {
        [Fact]
        public async Task SwaggerEndpoints_ServeDocumentAndUi()
        {
            string originalAuthority = Environment.GetEnvironmentVariable("JWTAUTHORITY");
            Environment.SetEnvironmentVariable("JWTAUTHORITY", "http://localhost/realms/openrmf");
            try
            {
                using IHost host = new HostBuilder()
                    .ConfigureWebHostDefaults(web => web
                        .UseKestrel()
                        .UseUrls("http://127.0.0.1:0")
                        .UseSetting(WebHostDefaults.ApplicationKey, typeof(Startup).Assembly.FullName)
                        .UseStartup<Startup>())
                    .Build();
                await host.StartAsync(TestContext.Current.CancellationToken);

                string address = host.Services.GetRequiredService<IServer>()
                    .Features.Get<IServerAddressesFeature>().Addresses.Single();
                using HttpClient client = new HttpClient { BaseAddress = new Uri(address) };
                using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json", TestContext.Current.CancellationToken));
                JsonElement root = document.RootElement;
                Assert.StartsWith("3.0.", root.GetProperty("openapi").GetString());
                Assert.Equal("OpenRMF Audit API", root.GetProperty("info").GetProperty("title").GetString());
                Assert.Equal("v1", root.GetProperty("info").GetProperty("version").GetString());
                Assert.True(root.GetProperty("paths").TryGetProperty("/", out _));
                Assert.True(root.GetProperty("paths").TryGetProperty("/{id}", out _));
                Assert.True(root.GetProperty("paths").TryGetProperty("/healthz", out _));
                Assert.Contains("Swagger UI", await client.GetStringAsync("/swagger/index.html", TestContext.Current.CancellationToken));
            }
            finally
            {
                Environment.SetEnvironmentVariable("JWTAUTHORITY", originalAuthority);
            }
        }
    }
}
