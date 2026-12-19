using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;

using Learning.Api.Auth;
using Learning.Application.Ports;
using Learning.Application.ReadModels;
using Learning.Application.UseCases;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;

using Microsoft.AspNetCore.Mvc;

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

        public static void MapCompletion(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/lessons/{slug}/completion", CompleteAsync)
                .RequireAuthorization(AuthRules.Student);
        }

        public static void MapRead(IEndpointRouteBuilder endpoints)
        {
            endpoints.MapGet("/lessons/{slug}", ReadAsync)
                .AllowAnonymous()
                .Produces<LessonDetail>(StatusCodes.Status200OK, "application/json");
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
                    request.Order,
                    request.Level),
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
            CompleteLessonHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<LessonCompletion> completed = await handler.HandleAsync(
                new CompleteLessonCommand(slug),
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
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            (LessonDetail Detail, int Version)? lesson = await read.FindLessonAsync(
                slug,
                ActorScope.Of(actor),
                RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString()),
                cancellationToken,
                actor.IsOwner);
            if (lesson is null)
            {
                return ProblemResults.From(httpContext, new ResultError(ResultErrorKind.NotFound, "learning.lesson.not_found"));
            }

            return new ReadResult(lesson.Value.Detail, EntityTag.Format(lesson.Value.Version));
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
            private readonly LessonDetail _view;
            private readonly string _etag;

            public ReadResult(LessonDetail view, string etag)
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