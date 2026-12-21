using System.Net;
using System.Text;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

namespace JJDevHub.Gateway.Tests
{
    public sealed class CorsTests
    {
        [Fact]
        public async Task Unknown_origin_gets_no_allow_header()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage request = OriginGet("https://evil.example");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
            HeaderText(response).Contains('*').ShouldBeFalse();
        }

        [Fact]
        public async Task Local_dev_origin_is_allowed()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage request = OriginGet("http://localhost:5173");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe("http://localhost:5173");
            response.Headers.GetValues("Access-Control-Allow-Credentials").Single().ShouldBe("true");
        }

        [Fact]
        public async Task Product_origin_is_allowed()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage request = OriginGet("https://hub.jjdevhub.com");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe("https://hub.jjdevhub.com");
            response.Headers.GetValues("Access-Control-Allow-Credentials").Single().ShouldBe("true");
        }

        [Fact]
        public async Task Production_omits_localhost_origin()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory(environment: "Production");
            using HttpClient client = factory.CreateClient();
            using HttpRequestMessage localhostRequest = OriginGet("http://localhost:5173");
            using HttpRequestMessage productRequest = OriginGet("https://hub.jjdevhub.com");

            using HttpResponseMessage localhost = await client.SendAsync(localhostRequest, cancellationToken);
            using HttpResponseMessage product = await client.SendAsync(productRequest, cancellationToken);

            localhost.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
            product.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe("https://hub.jjdevhub.com");
        }

        [Fact]
        public async Task Hardening_config_sets_limit_and_origins()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            IHostEnvironment environment = factory.Services.GetRequiredService<IHostEnvironment>();
            string productionText = await File.ReadAllTextAsync(
                Path.Combine(environment.ContentRootPath, "appsettings.json"),
                cancellationToken);
            string developmentText = await File.ReadAllTextAsync(
                Path.Combine(environment.ContentRootPath, "appsettings.Development.json"),
                cancellationToken);
            using JsonDocument production = JsonDocument.Parse(productionText);
            using JsonDocument development = JsonDocument.Parse(developmentText);
            JsonElement productionHardening = production.RootElement.GetProperty("Hardening");
            JsonElement developmentHardening = development.RootElement.GetProperty("Hardening");

            productionHardening.GetProperty("AuthPermitLimit").GetInt32().ShouldBe(30);
            productionHardening.GetProperty("AuthWindowSeconds").GetInt32().ShouldBe(10);
            productionHardening.GetProperty("AllowedOrigins").GetArrayLength().ShouldBe(1);
            productionHardening.GetProperty("AllowedOrigins")[0].GetString().ShouldBe("https://hub.jjdevhub.com");
            developmentHardening.GetProperty("AuthPermitLimit").GetInt32().ShouldBeGreaterThan(0);
            developmentHardening.GetProperty("AllowedOrigins").GetArrayLength().ShouldBe(2);
            developmentHardening.GetProperty("AllowedOrigins")[0].GetString().ShouldBe("https://hub.jjdevhub.com");
            developmentHardening.GetProperty("AllowedOrigins")[1].GetString().ShouldBe("http://localhost:5173");
        }

        [Fact]
        public async Task Preflight_lists_web_headers_without_a_star()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Options, "/versions");
            request.Headers.TryAddWithoutValidation("Origin", "http://localhost:5173");
            request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "PUT");
            request.Headers.TryAddWithoutValidation(
                "Access-Control-Request-Headers",
                "authorization,content-type,idempotency-key,if-match,accept-language");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string allowedHeaders = string.Join(',', response.Headers.GetValues("Access-Control-Allow-Headers"));

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe("http://localhost:5173");
            response.Headers.GetValues("Access-Control-Allow-Origin").ShouldNotContain("*");
            allowedHeaders.Contains("authorization", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
            allowedHeaders.Contains("content-type", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
            allowedHeaders.Contains("idempotency-key", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
            allowedHeaders.Contains("if-match", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
            allowedHeaders.Contains("accept-language", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
            allowedHeaders.Contains('*').ShouldBeFalse();
        }

        [Fact]
        public async Task Preflight_allows_delete()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new HardeningGatewayFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Options, "/contact/devices");
            request.Headers.TryAddWithoutValidation("Origin", "http://localhost:5173");
            request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "DELETE");
            request.Headers.TryAddWithoutValidation(
                "Access-Control-Request-Headers",
                "authorization,content-type");

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            string allowedMethods = string.Join(',', response.Headers.GetValues("Access-Control-Allow-Methods"));

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            response.Headers.GetValues("Access-Control-Allow-Origin").Single().ShouldBe("http://localhost:5173");
            allowedMethods.Contains("DELETE", StringComparison.OrdinalIgnoreCase).ShouldBeTrue();
        }

        private static HttpRequestMessage OriginGet(string origin)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/versions");
            request.Headers.TryAddWithoutValidation("Origin", origin);
            return request;
        }

        private static string HeaderText(HttpResponseMessage response)
        {
            var text = new StringBuilder();
            foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers)
            {
                text.Append(header.Key);
                text.Append(':');
                foreach (string value in header.Value)
                {
                    text.Append(value);
                }
            }

            return text.ToString();
        }
    }
}