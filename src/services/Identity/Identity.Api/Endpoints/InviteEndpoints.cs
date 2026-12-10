using Identity.Application.UseCases;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

namespace Identity.Api.Endpoints
{
    public static class InviteEndpoints
    {
        public const string DevRoleHeader = "X-Dev-Role";

        public static void Map(WebApplication app)
        {
            app.MapPost("/invites", IssueAsync);
        }

        private static async Task<IResult> IssueAsync(
            IssueInviteHandler handler,
            HttpContext httpContext,
            IHostEnvironment environment,
            CancellationToken cancellationToken)
        {
            if (!IsDevelopmentOwner(httpContext, environment))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status403Forbidden, "identity.owner.required");
            }

            Result<IssuedInvite> issued = await handler.HandleAsync(new IssueInviteCommand(), cancellationToken);
            if (!issued.IsSuccess)
            {
                return ProblemResults.From(httpContext, issued.Error);
            }

            IssuedInvite invite = issued.Value;
            return Results.Json(
                new InviteIssuedResponse(invite.Code, invite.Role, invite.ExpiresAt),
                statusCode: StatusCodes.Status201Created);
        }

        private static bool IsDevelopmentOwner(HttpContext httpContext, IHostEnvironment environment)
        {
            if (!environment.IsDevelopment())
            {
                return false;
            }

            string header = httpContext.Request.Headers[DevRoleHeader].ToString();
            return string.Equals(header, Account.Owner, StringComparison.Ordinal);
        }
    }
}