using System.Net;
using System.Net.Http.Headers;

using JJDevHub.Auth;
using JJDevHub.Testing;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class AuditAuthorizationTests
    {
        [Fact]
        public Task Student_audit_verify_is_forbidden()
        {
            return Expect("/audit/verify", AuthRules.Student, HttpStatusCode.Forbidden);
        }

        [Fact]
        public Task Student_audit_list_is_forbidden()
        {
            return Expect("/audit", AuthRules.Student, HttpStatusCode.Forbidden);
        }

        [Fact]
        public Task Guest_audit_verify_is_unauthorized()
        {
            return Expect("/audit/verify", null, HttpStatusCode.Unauthorized);
        }

        private static async Task Expect(string path, string? role, HttpStatusCode status)
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new LearningApiFactory();
            using HttpClient client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            if (role is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", JwksStub.Shared.Issue(role, "student-1"));
            }

            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            response.StatusCode.ShouldBe(status);
        }
    }
}