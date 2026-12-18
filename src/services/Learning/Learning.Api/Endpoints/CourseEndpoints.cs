using JJDevHub.Shared.Kernel;

using Learning.Api.Auth;
using Learning.Application.Ports;
using Learning.Application.ReadModels;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;

using Microsoft.AspNetCore.Mvc;

namespace Learning.Api.Endpoints
{
    public static class CourseEndpoints
    {
        public static void MapPosts(RouteGroupBuilder posts)
        {
            posts.MapPost("/courses", PublishAsync).WithMetadata(new IdempotencyScope("publish-course"));
        }

        public static void MapRevision(RouteGroupBuilder writes)
        {
            writes.MapPut("/courses/{slug}", ReviseAsync);
        }

        public static void MapRead(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/courses", ListAsync)
                .AllowAnonymous()
                .Produces<IReadOnlyList<CourseListItem>>(StatusCodes.Status200OK, "application/json");
            endpoints.MapGet("/courses/{slug}", ReadAsync)
                .AllowAnonymous()
                .Produces<CourseDetail>(StatusCodes.Status200OK, "application/json");
            endpoints.MapGet("/courses/{slug}/lessons", ListLessonsAsync)
                .AllowAnonymous()
                .Produces<IReadOnlyList<LessonOutline>>(StatusCodes.Status200OK, "application/json");
        }

        private static async Task<IResult> PublishAsync(
            PublishCourseRequest request,
            PublishCourseHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<Guid> published = await handler.HandleAsync(
                new PublishCourseCommand(request.Slug, request.TechnologySlug, request.TitlePl, request.TitleEn, request.Visibility),
                cancellationToken);
            if (!published.IsSuccess)
            {
                return ProblemResults.From(httpContext, published.Error);
            }

            return new CreatedResponse("/courses/" + request.Slug);
        }

        private static async Task<IResult> ReviseAsync(
            string slug,
            ReviseCourseRequest request,
            ReviseCourseHandler handler,
            ICourseRepository courses,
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

            Course? course = await courses.GetBySlugAsync(slug, cancellationToken);
            if (course is null)
            {
                return ProblemResults.From(httpContext, new ResultError(ResultErrorKind.NotFound, "learning.course.missing"));
            }

            if (course.Version != expected)
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status412PreconditionFailed, "learning.precondition.failed");
            }

            Result<int> revised = await handler.HandleAsync(
                new ReviseCourseCommand(slug, expected, request.TitlePl, request.TitleEn),
                cancellationToken);
            if (!revised.IsSuccess)
            {
                return ProblemResults.From(httpContext, revised.Error);
            }

            return new Revised(EntityTag.Format(revised.Value));
        }

        private static async Task<IResult> ListAsync(
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<CourseListItem> courses = await read.ListCoursesAsync(
                ActorScope.Of(actor),
                RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString()),
                cancellationToken);
            return Results.Ok(courses);
        }

        private static async Task<IResult> ReadAsync(
            string slug,
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            (CourseDetail Detail, int Version)? course = await read.FindCourseAsync(
                slug,
                ActorScope.Of(actor),
                RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString()),
                cancellationToken,
                actor.IsOwner);
            if (course is null)
            {
                return ProblemResults.From(httpContext, new ResultError(ResultErrorKind.NotFound, "learning.course.missing"));
            }

            return new ReadResult(course.Value.Detail, EntityTag.Format(course.Value.Version));
        }

        private static async Task<IResult> ListLessonsAsync(
            string slug,
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            VisibilityScope scope = ActorScope.Of(actor);
            ContentLanguage language = RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString());
            (CourseDetail Detail, int Version)? course = await read.FindCourseAsync(
                slug,
                scope,
                language,
                cancellationToken);
            if (course is null)
            {
                return ProblemResults.From(httpContext, new ResultError(ResultErrorKind.NotFound, "learning.course.missing"));
            }

            IReadOnlyList<LessonOutline> lessons = await read.ListLessonOutlinesAsync(
                slug,
                scope,
                language,
                cancellationToken);
            return Results.Ok(lessons);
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
            private readonly CourseDetail _view;
            private readonly string _etag;

            public ReadResult(CourseDetail view, string etag)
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