using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Identity.Application.UseCases;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Shouldly;

namespace Identity.Api.Tests
{
    public sealed class RegistrationEndpointTests
    {
        [Fact]
        public async Task Accepted_registration_can_be_read_without_password()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            Result<Invite> issued = Invite.Issue(InviteCodes.Create(), TimeProvider.System);
            issued.IsSuccess.ShouldBeTrue();
            factory.SeedInvite(issued.Value);
            using HttpClient client = factory.CreateClient();
            const string password = "student-secret-phrase";

            using HttpResponseMessage created = await client.PostAsJsonAsync(
                "/register",
                new { email = "student@example.com", password, code = issued.Value.Code },
                cancellationToken);
            string body = await created.Content.ReadAsStringAsync(cancellationToken);
            created.StatusCode.ShouldBe(HttpStatusCode.Accepted);
            body.Contains(password, StringComparison.Ordinal).ShouldBeFalse();
            using JsonDocument document = JsonDocument.Parse(body);
            Guid id = document.RootElement.GetProperty("registrationId").GetGuid();

            using HttpResponseMessage read = await client.GetAsync("/registrations/" + id.ToString("D"), cancellationToken);
            string status = await read.Content.ReadAsStringAsync(cancellationToken);

            read.StatusCode.ShouldBe(HttpStatusCode.OK);
            status.Contains("WaitingForLearning", StringComparison.Ordinal).ShouldBeTrue();
            status.Contains(password, StringComparison.Ordinal).ShouldBeFalse();
            status.Contains("password", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
        }

        [Fact]
        public async Task Expired_invite_is_unprocessable_and_creates_no_account()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            await using var factory = new IdentityApiFactory();
            Result<Invite> issued = Invite.Issue(InviteCodes.Create(), new PastClock());
            issued.IsSuccess.ShouldBeTrue();
            factory.SeedInvite(issued.Value);
            using HttpClient client = factory.CreateClient();

            using HttpResponseMessage response = await client.PostAsJsonAsync(
                "/register",
                new { email = "student@example.com", password = "student-secret-phrase", code = issued.Value.Code },
                cancellationToken);
            string body = await response.Content.ReadAsStringAsync(cancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
            body.Contains("identity.invite.expired", StringComparison.Ordinal).ShouldBeTrue();
        }

        private sealed class PastClock : TimeProvider
        {
            public override DateTimeOffset GetUtcNow()
            {
                return DateTimeOffset.UtcNow.AddDays(-8);
            }
        }
    }
}
