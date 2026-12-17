using JJDevHub.Shared.Kernel;

using Learning.Api.Auth;
using Learning.Api.Endpoints;
using Learning.Application.Ports;
using Learning.Application.ReadModels;
using Learning.Application.UseCases.Handlers;
using Learning.Application.UseCases.Queries;
using Learning.Infrastructure.Telemetry;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.AI;

namespace Learning.Api.Assistant
{
    public static class AssistantEndpoint
    {
        public static void Map(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/assistant/ask", AskAsync).RequireAuthorization(LearningAuth.Assistant);
        }

        private static async Task<IResult> AskAsync(
            AskCourseRequest request,
            AskCourseHandler handler,
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            IHostEnvironment environment,
            ILoggerFactory loggerFactory,
            IConfiguration configuration,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            if (environment.IsDevelopment())
            {
                loggerFactory.CreateLogger("Learning.Assistant").LogDebug(
                    "Pytanie asystenta: {Question}",
                    request.Question);
            }

            VisibilityScope scope = ActorScope.Of(actor);
            ContentLanguage language = RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString());
            var used = new List<string>();
            IReadOnlyList<AIFunction> tools = CourseTools.Create(read, scope, language, used);
            IChatClient? chat = httpContext.RequestServices.GetService<IChatClient>();
            string? model = configuration["ASSISTANT_MODEL"];
            Result<AssistantAnswer> result = await handler.HandleAsync(
                new AskCourseQuery(request.CourseSlug, request.Question, scope, language),
                read,
                chat,
                tools,
                used,
                LearningTelemetry.Source,
                model ?? "",
                cancellationToken);
            if (!result.IsSuccess)
            {
                return Problem(httpContext, result.Error);
            }

            return Results.Ok(result.Value);
        }

        private static IResult Problem(HttpContext httpContext, ResultError error)
        {
            if (error.Code == "learning.assistant.unavailable")
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status503ServiceUnavailable, error.Code);
            }

            return ProblemResults.From(httpContext, error);
        }
    }
}