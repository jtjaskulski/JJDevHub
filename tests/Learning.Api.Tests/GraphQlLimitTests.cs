using System.Net;
using System.Text.Json;

using Learning.Application.ReadModels;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class GraphQlLimitTests
    {
        [Fact]
        public async Task Query_deeper_than_the_limit_does_not_load_courses()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningApiFactory origin = new();
            origin.AddCatalogTechnology("dotnet", "C#", "C#");
            var counter = new CourseReadCounter();
            await using WebApplicationFactory<Program> factory = origin.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Learning:GraphQL:MaxExecutionDepth", "4");
                builder.UseSetting("Learning:GraphQL:MaxFieldCost", "1000000");
                builder.UseSetting("Learning:GraphQL:MaxTypeCost", "1000000");
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton(counter);
                    services.RemoveAll<IReadQueries>();
                    services.AddSingleton<IReadQueries>(new CountingReadQueries(origin.ReadQueries, counter));
                });
            });
            using HttpClient client = factory.CreateClient();
            const string deep = """
                query {
                  technology(slug: "dotnet") {
                    courses {
                      technology {
                        courses { slug }
                      }
                    }
                  }
                }
                """;
            const string shallow = """
                query {
                  technology(slug: "dotnet") { courses { slug } }
                }
                """;

            using HttpResponseMessage rejected = await client.SendAsync(GraphQlHttp.Post(deep), cancellationToken);
            string rejectedBody = await rejected.Content.ReadAsStringAsync(cancellationToken);
            int afterDeep = counter.Count;
            using HttpResponseMessage accepted = await client.SendAsync(GraphQlHttp.Post(shallow), cancellationToken);
            string acceptedBody = await accepted.Content.ReadAsStringAsync(cancellationToken);

            rejected.StatusCode.ShouldBe(HttpStatusCode.BadRequest, rejectedBody);
            rejectedBody.ShouldContain("errors");
            afterDeep.ShouldBe(0);
            accepted.StatusCode.ShouldBe(HttpStatusCode.OK);
            GraphQlHttp.ErrorCode(acceptedBody).ShouldBeNull();
            counter.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Query_with_too_many_nodes_does_not_load_courses()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using LearningApiFactory origin = new();
            origin.AddCatalogTechnology("dotnet", "C#", "C#");
            var counter = new CourseReadCounter();
            await using WebApplicationFactory<Program> factory = origin.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Learning:GraphQL:MaxAllowedNodes", "5");
                builder.ConfigureTestServices(services =>
                {
                    services.AddSingleton(counter);
                    services.RemoveAll<IReadQueries>();
                    services.AddSingleton<IReadQueries>(new CountingReadQueries(origin.ReadQueries, counter));
                });
            });
            using HttpClient client = factory.CreateClient();
            const string query = """
                query {
                  a: technology(slug: "dotnet") { courses { slug } }
                  b: technology(slug: "dotnet") { courses { slug } }
                  c: technology(slug: "dotnet") { courses { slug } }
                }
                """;

            using HttpResponseMessage response = await client.SendAsync(GraphQlHttp.Post(query), cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            GraphQlHttp.ErrorCode(body).ShouldNotBeNull();
            counter.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Get_graphql_does_not_return_catalog_data()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            factory.AddCatalogTechnology("znacznik", "znacznik-katalogu-get", "marker");
            using HttpClient client = factory.CreateClient();
            const string query = """
                query {
                  technology(slug: "znacznik") { name }
                }
                """;

            using HttpResponseMessage posted = await client.SendAsync(GraphQlHttp.Post(query), cancellationToken);
            string postedBody = await posted.Content.ReadAsStringAsync(cancellationToken);
            string path = "/graphql?query=" + Uri.EscapeDataString("{ technology(slug: \"znacznik\") { name } }");
            using HttpResponseMessage response = await client.GetAsync(path, cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            posted.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument document = JsonDocument.Parse(postedBody);
            document.RootElement.GetProperty("data").GetProperty("technology").GetProperty("name").GetString()
                .ShouldBe("znacznik-katalogu-get");
            body.ShouldNotContain("znacznik-katalogu-get");
        }
    }
}