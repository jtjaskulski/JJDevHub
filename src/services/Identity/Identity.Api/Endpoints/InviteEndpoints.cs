using Identity.Application.UseCases;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;

namespace Identity.Api.Endpoints
{
    public static class InviteEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapPost("/invites", IssueAsync).RequireAuthorization(AuthRules.Owner);
        }

        private static async Task<IResult> IssueAsync(
            IssueInviteHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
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
    }
}