using Identity.Api.Endpoints;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Identity.Api.Auth
{
    public sealed class InviteAuthorizationResult : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _next = new();

        public async Task HandleAsync(
            RequestDelegate next,
            HttpContext context,
            AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult)
        {
            if (authorizeResult.Forbidden)
            {
                await ProblemResults.Status(context, StatusCodes.Status403Forbidden, "identity.owner.required")
                    .ExecuteAsync(context);
                return;
            }

            await _next.HandleAsync(next, context, policy, authorizeResult);
        }
    }
}