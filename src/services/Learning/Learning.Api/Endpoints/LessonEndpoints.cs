using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;

namespace Learning.Api.Endpoints
{
    public static class LessonEndpoints
    {
        public static void MapPosts(RouteGroupBuilder posts)
        {
            posts.MapPost("/courses/{courseSlug}/lessons", PublishAsync)
                .WithMetadata(new IdempotencyScope("publish-lesson", "courseSlug"));
        }

        public static void MapRevision(RouteGroupBuilder writes)
        {
            writes.MapPut("/lessons/{slug}", ReviseAsync);
        }

        public static void MapCompletion(RouteGroupBuilder writes)
        {
            writes.MapPost("/lessons/{slug}/completion", CompleteAsync);
        }

        public static void MapRead(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/lessons/{slug}", ReadAsync);
        }

        private static async Task<IResult> PublishAsync(
            string courseSlug,
            PublishLessonRequest request,
            PublishLessonHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<Guid> published = await handler.HandleAsync(
                new PublishLessonCommand(
                    request.Slug,
                    courseSlug,
                    request.TitlePl,
                    request.TitleEn,
                    request.BodyPl,
                    request.BodyEn,
                    request.Visibility,
                    request.Order),
                cancellationToken);
            if (!published.IsSuccess)
            {
                return ProblemResults.From(httpContext, published.Error);
            }

            return new CreatedResponse("/lessons/" + request.Slug);
        }

        private static async Task<IResult> ReviseAsync(
            string slug,
            ReviseLessonRequest request,
            ReviseLessonHandler handler,
            ILessonRepository lessons,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            if (httpContext.Request.Headers.IfMatch.Count == 0)
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status428PreconditionRequired, "learning.precondition.required");
            }

            if (!EntityTag.TryParse(httpContext.Request.Headers.IfMatch.ToString(), out int expected))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status412PreconditionFailed, "learning.precondition.failed");
            }

            Lesson? lesson = await lessons.GetBySlugAsync(slug, cancellationToken);
            if (lesson is null)
            {
                return ProblemResults.From(httpContext, new ResultError(ResultErrorKind.NotFound, "learning.lesson.missing"));
            }

            if (lesson.Version != expected)
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status412PreconditionFailed, "learning.precondition.failed");
            }

            Result<int> revised = await handler.HandleAsync(
                new ReviseLessonCommand(
                    slug,
                    expected,
                    request.TitlePl,
                    request.TitleEn,
                    request.BodyPl,
                    request.BodyEn,
                    request.Visibility,
                    request.Order,
                    null),
                cancellationToken);
            if (!revised.IsSuccess)
            {
                return ProblemResults.From(httpContext, revised.Error);
            }

            return new Revised(EntityTag.Format(revised.Value));
        }

        private static async Task<IResult> CompleteAsync(
            string slug,
            CompleteLessonRequest request,
            CompleteLessonHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<LessonCompletion> completed = await handler.HandleAsync(
                new CompleteLessonCommand(slug, request.StudentId),
                cancellationToken);
            if (!completed.IsSuccess)
            {
                return ProblemResults.From(httpContext, completed.Error);
            }

            var view = new LessonCompletionView(completed.Value.CompletedAt);
            if (completed.Value.Created)
            {
                return Results.Json(view, statusCode: StatusCodes.Status201Created);
            }

            return Results.Ok(view);
        }

        private static async Task<IResult> ReadAsync(
            string slug,
            ILessonRepository lessons,
            LearningExposeAll exposeAll,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Lesson? lesson = await lessons.GetBySlugAsync(slug, cancellationToken);
            if (lesson is null || Hidden(lesson, exposeAll))
            {
                return ProblemResults.From(httpContext, new ResultError(ResultErrorKind.NotFound, "learning.lesson.not_found"));
            }

            return new ReadResult(View(lesson), EntityTag.Format(lesson.Version));
        }

        private static bool Hidden(Lesson lesson, LearningExposeAll exposeAll)
        {
            if (exposeAll.Enabled)
            {
                return false;
            }

            return lesson.Visibility != Visibility.Public;
        }

        private static LessonView View(Lesson lesson)
        {
            return new LessonView(
                lesson.Slug.Value,
                lesson.CourseSlug.Value,
                lesson.Name.Polish,
                lesson.Name.English,
                lesson.Body.Polish,
                lesson.Body.English,
                lesson.Order,
                VisibilityName(lesson.Visibility));
        }

        private static string VisibilityName(Visibility visibility)
        {
            switch (visibility)
            {
                case Visibility.Public:
                    return "public";
                case Visibility.Students:
                    return "students";
                case Visibility.Private:
                    return "private";
                default:
                    throw new InvalidOperationException("learning.visibility.unknown");
            }
        }

        private sealed class Revised : IResult
        {
            private readonly string _etag;

            public Revised(string etag)
            {
                _etag = etag;
            }

            public Task ExecuteAsync(HttpContext httpContext)
            {
                httpContext.Response.StatusCode = StatusCodes.Status204NoContent;
                httpContext.Response.Headers.ETag = _etag;
                return Task.CompletedTask;
            }
        }

        private sealed class ReadResult : IResult
        {
            private readonly LessonView _view;
            private readonly string _etag;

            public ReadResult(LessonView view, string etag)
            {
                _view = view;
                _etag = etag;
            }

            public Task ExecuteAsync(HttpContext httpContext)
            {
                httpContext.Response.Headers.ETag = _etag;
                return Results.Ok(_view).ExecuteAsync(httpContext);
            }
        }
    }
}