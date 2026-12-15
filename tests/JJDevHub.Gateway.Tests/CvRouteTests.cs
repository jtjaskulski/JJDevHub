using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Yarp.ReverseProxy.Configuration;

namespace JJDevHub.Gateway.Tests
{
    public sealed class CvRouteTests
    {
        [Fact]
        public void Cv_route_removes_prefix_and_writes_require_a_token()
        {
            using var factory = new WebApplicationFactory<Program>();
            string[]? prefixes = factory.Services.GetRequiredService<IConfiguration>().GetSection("Auth:WritePrefixes").Get<string[]>();
            IProxyConfig config = factory.Services.GetRequiredService<IProxyConfigProvider>().GetConfig();
            RouteConfig? cv = null;
            foreach (RouteConfig route in config.Routes)
            {
                if (route.RouteId == "cv")
                {
                    cv = route;
                }
            }

            prefixes.ShouldNotBeNull();
            prefixes.ShouldContain("/cv");
            cv.ShouldNotBeNull();
            bool found = false;
            if (cv.Transforms is not null)
            {
                foreach (IReadOnlyDictionary<string, string> transform in cv.Transforms)
                {
                    if (transform.TryGetValue("PathRemovePrefix", out string? prefix) && prefix == "/cv")
                    {
                        found = true;
                    }
                }
            }

            found.ShouldBeTrue();
            RouteConfig? root = null;
            foreach (RouteConfig route in config.Routes)
            {
                if (route.RouteId == "cv-root")
                {
                    root = route;
                }
            }

            root.ShouldNotBeNull();
            root.Match.Path.ShouldBe("/cv");
            root.Order.ShouldBe(-1);
            bool rootStrips = false;
            if (root.Transforms is not null)
            {
                foreach (IReadOnlyDictionary<string, string> transform in root.Transforms)
                {
                    if (transform.TryGetValue("PathRemovePrefix", out string? prefix) && prefix == "/cv")
                    {
                        rootStrips = true;
                    }
                }
            }

            rootStrips.ShouldBeTrue();
        }
    }
}