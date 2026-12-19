using Cv.Application;
using Cv.Application.UseCases.Commands;
using Cv.Application.UseCases.Handlers;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;

namespace Cv.Api.Endpoints
{
    public static class SectionEndpoints
    {
        public static void Map(WebApplication app)
        {
            RouteGroupBuilder writes = app.MapGroup(string.Empty);
            writes.RequireAuthorization(AuthRules.Owner);
            RouteGroupBuilder posts = writes.MapGroup(string.Empty);
            posts.AddEndpointFilter<IdempotencyFilter>();
            posts.MapPost("/profiles", CreateProfile).WithMetadata(new IdempotencyScope("create-profile"));
            posts.MapPost("/positions", CreatePosition).WithMetadata(new IdempotencyScope("create-position"));
            posts.MapPost("/projects", CreateProject).WithMetadata(new IdempotencyScope("create-project"));
            posts.MapPost("/educations", CreateEducation).WithMetadata(new IdempotencyScope("create-education"));
            posts.MapPost("/activities", CreateActivity).WithMetadata(new IdempotencyScope("create-activity"));
            posts.MapPost("/languages", CreateLanguage).WithMetadata(new IdempotencyScope("create-language"));
            posts.MapPost("/skills", CreateSkill).WithMetadata(new IdempotencyScope("create-skill"));
            posts.MapPost("/skills/{id}/removal", Remove).WithMetadata(new IdempotencyScope("remove-skill", "id"));
            writes.MapPut("/profiles/{id}", ReviseProfile);
            writes.MapPut("/positions/{id}", RevisePosition);
            writes.MapPut("/projects/{id}", ReviseProject);
            writes.MapPut("/educations/{id}", ReviseEducation);
            writes.MapPut("/activities/{id}", ReviseActivity);
            writes.MapPut("/languages/{id}", ReviseLanguage);
            writes.MapPut("/skills/{id}", ReviseSkill);
        }

        private static Task<IResult> CreateProfile(
            ProfileBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateAsync(
                handler,
                httpContext,
                "profiles",
                new CreateSectionCommand(
                    SectionKinds.Profile,
                    request.HeadlinePl,
                    request.HeadlineEn,
                    null,
                    null,
                    null,
                    null,
                    null,
                    request.Hidden),
                cancellationToken);
        }

        private static Task<IResult> CreatePosition(
            TextBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateText(SectionKinds.Position, "positions", request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> CreateEducation(
            TextBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateText(SectionKinds.Education, "educations", request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> CreateActivity(
            TextBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateText(SectionKinds.Activity, "activities", request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> CreateLanguage(
            TextBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateText(SectionKinds.Language, "languages", request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> CreateProject(
            ProjectBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateAsync(
                handler,
                httpContext,
                "projects",
                new CreateSectionCommand(
                    SectionKinds.Project,
                    null,
                    null,
                    request.TextPl,
                    request.TextEn,
                    request.TechnologySlugs,
                    null,
                    null,
                    request.Hidden),
                cancellationToken);
        }

        private static Task<IResult> CreateSkill(
            SkillBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateAsync(
                handler,
                httpContext,
                "skills",
                new CreateSectionCommand(
                    SectionKinds.Skill,
                    null,
                    null,
                    null,
                    null,
                    null,
                    request.TechnologySlug,
                    request.Level,
                    request.Hidden),
                cancellationToken);
        }

        private static Task<IResult> Remove(
            Guid id,
            RemoveSkillBody request,
            RemoveSkillHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            _ = request;
            IResult? rejected = MissingVersion(httpContext, out int expected);
            if (rejected is not null)
            {
                return Task.FromResult(rejected);
            }

            return FinishAsync(
                handler.HandleAsync(new RemoveSkillCommand(id, expected), cancellationToken),
                httpContext,
                null);
        }

        private static Task<IResult> ReviseProfile(
            Guid id,
            ProfileBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseAsync(
                httpContext,
                handler,
                expected => new ReviseSectionCommand(
                    SectionKinds.Profile,
                    id,
                    expected,
                    request.HeadlinePl,
                    request.HeadlineEn,
                    null,
                    null,
                    null,
                    null,
                    null,
                    request.Hidden),
                cancellationToken);
        }

        private static Task<IResult> RevisePosition(
            Guid id,
            TextBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseText(SectionKinds.Position, id, request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> ReviseEducation(
            Guid id,
            TextBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseText(SectionKinds.Education, id, request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> ReviseActivity(
            Guid id,
            TextBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseText(SectionKinds.Activity, id, request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> ReviseLanguage(
            Guid id,
            TextBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseText(SectionKinds.Language, id, request, handler, httpContext, cancellationToken);
        }

        private static Task<IResult> ReviseProject(
            Guid id,
            ProjectBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseAsync(
                httpContext,
                handler,
                expected => new ReviseSectionCommand(
                    SectionKinds.Project,
                    id,
                    expected,
                    null,
                    null,
                    request.TextPl,
                    request.TextEn,
                    request.TechnologySlugs,
                    null,
                    null,
                    request.Hidden),
                cancellationToken);
        }

        private static Task<IResult> ReviseSkill(
            Guid id,
            SkillBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseAsync(
                httpContext,
                handler,
                expected => new ReviseSectionCommand(
                    SectionKinds.Skill,
                    id,
                    expected,
                    null,
                    null,
                    null,
                    null,
                    null,
                    request.TechnologySlug,
                    request.Level,
                    request.Hidden),
                cancellationToken);
        }

        private static Task<IResult> CreateText(
            string kind,
            string collection,
            TextBody request,
            CreateSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return CreateAsync(
                handler,
                httpContext,
                collection,
                new CreateSectionCommand(kind, null, null, request.TextPl, request.TextEn, null, null, null, request.Hidden),
                cancellationToken);
        }

        private static Task<IResult> ReviseText(
            string kind,
            Guid id,
            TextBody request,
            ReviseSectionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            return ReviseAsync(
                httpContext,
                handler,
                expected => new ReviseSectionCommand(
                    kind,
                    id,
                    expected,
                    null,
                    null,
                    request.TextPl,
                    request.TextEn,
                    null,
                    null,
                    null,
                    request.Hidden),
                cancellationToken);
        }

        private static async Task<IResult> CreateAsync(
            CreateSectionHandler handler,
            HttpContext httpContext,
            string collection,
            CreateSectionCommand command,
            CancellationToken cancellationToken)
        {
            Result<SectionWrite> created = await handler.HandleAsync(command, cancellationToken);
            if (!created.IsSuccess)
            {
                return ProblemResults.From(httpContext, created.Error);
            }

            string location = "/" + collection + "/" + created.Value.Id.ToString("D");
            return new StatusResult(StatusCodes.Status201Created, location, EntityTag.Format(created.Value.Version));
        }

        private static Task<IResult> ReviseAsync(
            HttpContext httpContext,
            ReviseSectionHandler handler,
            Func<int, ReviseSectionCommand> command,
            CancellationToken cancellationToken)
        {
            IResult? rejected = MissingVersion(httpContext, out int expected);
            if (rejected is not null)
            {
                return Task.FromResult(rejected);
            }

            return FinishAsync(handler.HandleAsync(command(expected), cancellationToken), httpContext, null);
        }

        private static async Task<IResult> FinishAsync(
            Task<Result<SectionWrite>> operation,
            HttpContext httpContext,
            string? location)
        {
            Result<SectionWrite> result = await operation;
            if (!result.IsSuccess)
            {
                return ProblemResults.From(httpContext, result.Error);
            }

            int status = location is null ? StatusCodes.Status204NoContent : StatusCodes.Status201Created;
            return new StatusResult(status, location, EntityTag.Format(result.Value.Version));
        }

        private static IResult? MissingVersion(HttpContext httpContext, out int version)
        {
            if (httpContext.Request.Headers.IfMatch.Count == 0)
            {
                version = 0;
                return ProblemResults.Status(httpContext, StatusCodes.Status428PreconditionRequired, "cv.precondition.required");
            }

            if (!EntityTag.TryParse(httpContext.Request.Headers.IfMatch.ToString(), out version))
            {
                return ProblemResults.Status(httpContext, StatusCodes.Status412PreconditionFailed, "cv.precondition.failed");
            }

            return null;
        }

        private sealed class StatusResult : IResult
        {
            private readonly int _status;
            private readonly string? _location;
            private readonly string _etag;

            public StatusResult(int status, string? location, string etag)
            {
                _status = status;
                _location = location;
                _etag = etag;
            }

            public Task ExecuteAsync(HttpContext httpContext)
            {
                httpContext.Response.StatusCode = _status;
                httpContext.Response.Headers.ETag = _etag;
                if (!string.IsNullOrWhiteSpace(_location))
                {
                    httpContext.Response.Headers.Location = _location;
                }

                return Task.CompletedTask;
            }
        }
    }
}