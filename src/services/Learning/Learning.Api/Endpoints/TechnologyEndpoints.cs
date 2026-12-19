using JJDevHub.Shared.Kernel;

using Learning.Api.Auth;
using Learning.Application.Ports;
using Learning.Application.ReadModels;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;

using Microsoft.AspNetCore.Mvc;

namespace Learning.Api.Endpoints
{
    public static class TechnologyEndpoints
    {
        public static void Map(RouteGroupBuilder posts)
        {
            posts.MapPost("/technologies", PublishAsync).WithMetadata(new IdempotencyScope("publish-technology"));
        }

        public static void MapRead(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/technologies/{slug}", ReadAsync)
                .AllowAnonymous()
                .Produces<TechnologyPage>(StatusCodes.Status200OK, "application/json");
        }

        private static async Task<IResult> PublishAsync(
            PublishTechnologyRequest request,
            PublishTechnologyHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<Guid> published = await handler.HandleAsync(
                new PublishTechnologyCommand(request.Slug, request.CategorySlug, request.TitlePl, request.TitleEn),
                cancellationToken);
            if (!published.IsSuccess)
            {
                return ProblemResults.From(httpContext, published.Error);
            }

            return new CreatedResponse("/technologies/" + request.Slug);
        }

        private static async Task<IResult> ReadAsync(
            string slug,
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            ContentLanguage language = RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString());
            TechnologyDetail? technology = await read.FindTechnologyAsync(slug, language, cancellationToken);
            if (technology is null)
            {
                return ProblemResults.From(
                    httpContext,
                    new ResultError(ResultErrorKind.NotFound, "learning.technology.missing"));
            }

            IReadOnlyList<CourseByTechnology> courses = await read.ListCoursesByTechnologiesAsync(
                [slug],
                ActorScope.Of(actor),
                language,
                cancellationToken);
            return Results.Ok(new TechnologyPage(technology.Slug, technology.Name, courses));
        }
    }
}