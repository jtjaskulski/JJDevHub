using Contact.Application.Ports;
using Contact.Application.UseCases.Commands;
using Contact.Application.UseCases.Handlers;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Mvc;

namespace Contact.Api.Endpoints
{
    public static class DeviceEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapPut("/devices", RegisterAsync).RequireAuthorization(AuthRules.Owner);
            app.MapDelete("/devices", RemoveAsync).RequireAuthorization(AuthRules.Owner);
        }

        private static async Task<IResult> RegisterAsync(
            [FromBody] RegisterDeviceBody body,
            RegisterDeviceHandler handler,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(actor.Name))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status401Unauthorized, "contact.token.invalid");
            }

            Result saved = await handler.HandleAsync(
                new RegisterDeviceCommand(actor.Name, body.Token, body.Platform),
                cancellationToken);
            if (!saved.IsSuccess)
            {
                return ProblemResults.From(httpContext, saved.Error);
            }

            return Results.NoContent();
        }

        private static async Task<IResult> RemoveAsync(
            [FromBody] RemoveDeviceBody body,
            RemoveDeviceHandler handler,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(actor.Name))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status401Unauthorized, "contact.token.invalid");
            }

            Result removed = await handler.HandleAsync(new RemoveDeviceCommand(actor.Name, body.Token), cancellationToken);
            if (!removed.IsSuccess)
            {
                return ProblemResults.From(httpContext, removed.Error);
            }

            return Results.NoContent();
        }
    }
}