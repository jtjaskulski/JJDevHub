using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Yarp.ReverseProxy.Configuration;

namespace JJDevHub.Gateway.Tests
{
    public sealed class NewsRouteTests
    {
        [Fact]
        public void News_route_removes_prefix_and_writes_require_a_token()
        {
            using var factory = new WebApplicationFactory<Program>();
            string[]? prefixes = factory.Services.GetRequiredService<IConfiguration>().GetSection("Auth:WritePrefixes").Get<string[]>();
            IProxyConfig config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
            RouteConfig? news = null;
            foreach (RouteConfig route in config.Routes)
            {
                if (route.RouteId == "news")
                {
                    news = route;
                }
            }

            prefixes.ShouldNotBeNull();
            prefixes.ShouldContain("/news");
            news.ShouldNotBeNull();
            bool found = false;
            if (news.Transforms is not null)
            {
                foreach (IReadOnlyDictionary<string, string> transform in news.Transforms)
                {
                    if (transform.TryGetValue("PathRemovePrefix", out string? prefix) && prefix == "/news")
                    {
                        found = true;
                    }
                }
            }

            found.ShouldBeTrue();
        }
    }
}