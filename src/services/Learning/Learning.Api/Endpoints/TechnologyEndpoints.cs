using JJDevHub.Shared.Kernel;

using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;

namespace Learning.Api.Endpoints
{
    public static class TechnologyEndpoints
    {
        public static void Map(RouteGroupBuilder posts)
        {
            posts.MapPost("/technologies", PublishAsync).WithMetadata(new IdempotencyScope("publish-technology"));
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
    }
}