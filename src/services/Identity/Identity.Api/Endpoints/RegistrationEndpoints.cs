using Identity.Application.UseCases;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;

using JJDevHub.Shared.Kernel;

namespace Identity.Api.Endpoints
{
    public static class RegistrationEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapPost("/register", RegisterAsync)
                .Produces<RegistrationAcceptedResponse>(StatusCodes.Status202Accepted);
            app.MapGet("/registrations/{id:guid}", ReadAsync)
                .Produces<RegistrationStatusResponse>();
        }

        private static async Task<IResult> RegisterAsync(
            RegisterStudentRequest request,
            RegisterStudentHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            string correlation = httpContext.Request.Headers[Microsoft.Extensions.Hosting.Extensions.CorrelationHeader].ToString();
            Result<Guid> registered = await handler.HandleAsync(
                new RegisterStudentCommand(request.Email, request.Password, request.Code, correlation),
                cancellationToken);
            if (!registered.IsSuccess)
            {
                return ProblemResults.From(httpContext, registered.Error);
            }

            return Results.Json(
                new RegistrationAcceptedResponse(registered.Value),
                statusCode: StatusCodes.Status202Accepted);
        }

        private static async Task<IResult> ReadAsync(
            Guid id,
            GetRegistrationHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<RegistrationStatus> found = await handler.HandleAsync(id, cancellationToken);
            if (!found.IsSuccess)
            {
                return ProblemResults.From(httpContext, found.Error);
            }

            RegistrationStatus status = found.Value;
            return Results.Ok(new RegistrationStatusResponse(status.RegistrationId, status.State));
        }
    }
}