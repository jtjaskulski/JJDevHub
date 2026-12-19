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

        [Fact]
        public void Graphql_route_targets_learning()
        {
            using var factory = new WebApplicationFactory<Program>();
            IProxyConfigProvider provider = factory.Services.GetRequiredService<IProxyConfigProvider>();
            IProxyConfig config = provider.GetConfig();
            RouteConfig? graphql = null;
            foreach (RouteConfig route in config.Routes)
            {
                if (route.RouteId == "graphql")
                {
                    graphql = route;
                }
            }

            if (graphql is null)
            {
                throw new InvalidOperationException("Brak trasy graphql.");
            }

            graphql.ClusterId.ShouldBe("learning");
            graphql.Match.Path.ShouldBe("/graphql/{**catch-all}");
            bool removes = false;
            IReadOnlyList<IReadOnlyDictionary<string, string>>? transforms = graphql.Transforms;
            if (transforms is not null)
            {
                foreach (IReadOnlyDictionary<string, string> transform in transforms)
                {
                    if (transform.ContainsKey("PathRemovePrefix"))
                    {
                        removes = true;
                    }
                }
            }

            removes.ShouldBeFalse();
        }
    }
}