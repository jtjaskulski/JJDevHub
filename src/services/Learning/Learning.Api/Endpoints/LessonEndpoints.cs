using JJDevHub.Shared.Kernel;

using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;

namespace Learning.Api.Endpoints
{
    public static class LessonEndpoints
    {
        public static void Map(RouteGroupBuilder posts)
        {
            posts.MapPost("/lessons", PublishAsync).WithMetadata(new IdempotencyScope("publish-lesson"));
        }

        private static async Task<IResult> PublishAsync(
            PublishLessonRequest request,
            PublishLessonHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<Guid> published = await handler.HandleAsync(
                new PublishLessonCommand(
                    request.Slug,
                    request.CourseSlug,
                    request.TitlePl,
                    request.TitleEn,
                    request.BodyPl,
                    request.BodyEn,
                    request.Visibility),
                cancellationToken);
            if (!published.IsSuccess)
            {
                return ProblemResults.From(httpContext, published.Error);
            }

            return new CreatedResponse("/lessons/" + request.Slug);
        }
    }
}