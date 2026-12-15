using System.Net;
using System.Text;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Yarp.ReverseProxy.Configuration;

namespace JJDevHub.Gateway.Tests
{
    public sealed class ContactRouteTests
    {
        [Fact]
        public void Contact_route_removes_prefix_and_is_outside_catalog_writes()
        {
            using var factory = new WebApplicationFactory<Program>();
            string[]? prefixes = factory.Services.GetRequiredService<IConfiguration>().GetSection("Auth:WritePrefixes").Get<string[]>();
            IProxyConfig config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
            RouteConfig? contact = null;
            foreach (RouteConfig route in config.Routes)
            {
                if (route.RouteId == "contact")
                {
                    contact = route;
                }
            }

            prefixes.ShouldNotBeNull();
            prefixes.ShouldNotContain("/contact");
            contact.ShouldNotBeNull();
            bool found = false;
            if (contact.Transforms is not null)
            {
                foreach (IReadOnlyDictionary<string, string> transform in contact.Transforms)
                {
                    if (transform.TryGetValue("PathRemovePrefix", out string? prefix) && prefix == "/contact")
                    {
                        found = true;
                    }
                }
            }

            found.ShouldBeTrue();
        }

        [Fact]
        public async Task Anonymous_recruiter_post_reaches_the_origin_without_the_prefix()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30, contactOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();
            var request = new HttpRequestMessage(HttpMethod.Post, "/contact/inquiries/recruiter")
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            };

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            origin.Count.ShouldBe(1);
            origin.LastPath.ShouldBe("/inquiries/recruiter");
        }

        [Fact]
        public async Task Thirty_first_recruiter_post_returns_429()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30, contactOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 30; sent++)
            {
                using HttpRequestMessage request = Recruiter();
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            }

            using HttpRequestMessage limitedRequest = Recruiter();
            using HttpResponseMessage limited = await client.SendAsync(limitedRequest, cancellationToken);

            limited.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
            limited.Headers.Contains("Retry-After").ShouldBeTrue();
            origin.Count.ShouldBe(30);
        }

        [Fact]
        public async Task Thirty_first_student_post_is_outside_the_auth_limit()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            using var origin = CountingOrigin.Start();
            await using var factory = new HardeningGatewayFactory(origin.Address, 30, contactOrigin: origin.Address);
            using HttpClient client = factory.CreateClient();

            for (int sent = 0; sent < 31; sent++)
            {
                using HttpRequestMessage request = new(HttpMethod.Post, "/contact/inquiries/student")
                {
                    Content = new StringContent("{}", Encoding.UTF8, "application/json"),
                };
                using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
                response.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
            }

            origin.Count.ShouldBe(31);
        }

        private static HttpRequestMessage Recruiter()
        {
            return new HttpRequestMessage(HttpMethod.Post, "/contact/inquiries/recruiter")
            {
                Content = new StringContent("{}", Encoding.UTF8, "application/json"),
            };
        }
    }
}