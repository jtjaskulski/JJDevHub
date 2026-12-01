using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

using Yarp.ReverseProxy.Configuration;

namespace JJDevHub.Gateway.Tests
{
    public sealed class LearningRouteTests
    {
        [Fact]
        public void Learning_route_removes_prefix()
        {
            using var factory = new WebApplicationFactory<Program>();
            IProxyConfigProvider provider = factory.Services.GetRequiredService<IProxyConfigProvider>();
            IProxyConfig config = provider.GetConfig();
            RouteConfig? learning = null;
            foreach (RouteConfig route in config.Routes)
            {
                if (route.RouteId == "learning")
                {
                    learning = route;
                }
            }

            if (learning is null)
            {
                throw new InvalidOperationException("Brak trasy learning.");
            }

            bool found = false;
            IReadOnlyList<IReadOnlyDictionary<string, string>>? transforms = learning.Transforms;
            if (transforms is not null)
            {
                foreach (IReadOnlyDictionary<string, string> transform in transforms)
                {
                    if (transform.TryGetValue("PathRemovePrefix", out string? prefix) && prefix == "/learning")
                    {
                        found = true;
                    }
                }
            }

            found.ShouldBeTrue();
        }
    }
}