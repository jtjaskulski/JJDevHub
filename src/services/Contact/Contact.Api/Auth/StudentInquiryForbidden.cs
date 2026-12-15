using Contact.Api.Endpoints;
using Contact.Application.Ports;
using Contact.Domain;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Contact.Api.Auth
{
    public sealed class StudentInquiryForbidden : IAuthorizationMiddlewareResultHandler
    {
        private readonly AuthorizationMiddlewareResultHandler _next = new();

        public async Task HandleAsync(
            RequestDelegate next,
            HttpContext context,
            AuthorizationPolicy policy,
            PolicyAuthorizationResult authorizeResult)
        {
            if (authorizeResult.Forbidden && context.Request.Path.StartsWithSegments("/inquiries/student"))
            {
                await ProblemResults.Status(context, StatusCodes.Status403Forbidden, InquiryRules.StudentForbidden)
                    .ExecuteAsync(context);
                return;
            }

            await _next.HandleAsync(next, context, policy, authorizeResult);
        }
    }
}