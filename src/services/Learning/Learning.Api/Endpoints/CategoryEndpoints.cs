using JJDevHub.Shared.Kernel;

using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;

namespace Learning.Api.Endpoints
{
    public static class CategoryEndpoints
    {
        public static void Map(RouteGroupBuilder posts)
        {
            posts.MapPost("/categories", PublishAsync).WithMetadata(new IdempotencyScope("publish-category"));
        }

        private static async Task<IResult> PublishAsync(
            PublishCategoryRequest request,
            PublishCategoryHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<Guid> published = await handler.HandleAsync(
                new PublishCategoryCommand(request.Slug, request.TitlePl, request.TitleEn),
                cancellationToken);
            if (!published.IsSuccess)
            {
                return ProblemResults.From(httpContext, published.Error);
            }

            return new CreatedResponse("/categories/" + request.Slug);
        }
    }
}