using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Mvc;

using News.Api.Auth;
using News.Application.Ports;
using News.Application.ReadModels;
using News.Application.UseCases.Commands;
using News.Application.UseCases.Handlers;

namespace News.Api.Endpoints
{
    public static class ArticleEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapGet("/articles", ListAsync)
                .AllowAnonymous()
                .Produces<IReadOnlyList<ArticleListItem>>(StatusCodes.Status200OK, "application/json");
            app.MapGet("/articles/{slug}", ReadAsync)
                .AllowAnonymous()
                .Produces<ArticleDetail>(StatusCodes.Status200OK, "application/json");
            RouteGroupBuilder writes = app.MapGroup(string.Empty);
            writes.RequireAuthorization(AuthRules.Owner);
            RouteGroupBuilder posts = writes.MapGroup(string.Empty);
            posts.AddEndpointFilter<IdempotencyFilter>();
            posts.MapPost("/articles", CreateAsync).WithMetadata(new IdempotencyScope("create-article"));
            posts.MapPost("/articles/{slug}/publication", PublishAsync)
                .WithMetadata(new IdempotencyScope("publish-article", "slug"));
            writes.MapPut("/articles/{slug}", ReviseAsync);
        }

        private static async Task<IResult> CreateAsync(
            CreateArticleRequest request,
            CreateArticleHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            Result<int> created = await handler.HandleAsync(
                new CreateArticleCommand(
                    request.Slug,
                    request.TitlePl,
                    request.TitleEn,
                    request.BodyPl,
                    request.BodyEn,
                    request.Visibility),
                cancellationToken);
            if (!created.IsSuccess)
            {
                return ProblemResults.From(httpContext, created.Error);
            }

            return new StatusResult(StatusCodes.Status201Created, "/articles/" + request.Slug, EntityTag.Format(created.Value));
        }

        private static async Task<IResult> ReviseAsync(
            string slug,
            ReviseArticleRequest request,
            ReviseArticleHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            IResult? rejected = MissingVersion(httpContext, out int expected);
            if (rejected is not null)
            {
                return rejected;
            }

            Result<int> revised = await handler.HandleAsync(
                new ReviseArticleCommand(
                    slug,
                    expected,
                    request.TitlePl,
                    request.TitleEn,
                    request.BodyPl,
                    request.BodyEn,
                    request.Visibility),
                cancellationToken);
            if (!revised.IsSuccess)
            {
                return ProblemResults.From(httpContext, revised.Error);
            }

            return new StatusResult(StatusCodes.Status204NoContent, null, EntityTag.Format(revised.Value));
        }

        private static async Task<IResult> PublishAsync(
            string slug,
            PublishArticleRequest request,
            PublishArticleHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            _ = request;
            IResult? rejected = MissingVersion(httpContext, out int expected);
            if (rejected is not null)
            {
                return rejected;
            }

            Result<int> published = await handler.HandleAsync(
                new PublishArticleCommand(slug, expected),
                cancellationToken);
            if (!published.IsSuccess)
            {
                return ProblemResults.From(httpContext, published.Error);
            }

            return new StatusResult(StatusCodes.Status204NoContent, null, EntityTag.Format(published.Value));
        }

        private static async Task<IResult> ListAsync(
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<ArticleListItem> articles = await read.ListArticlesAsync(
                ActorScope.Of(actor),
                RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString()),
                cancellationToken);
            return Results.Ok(articles);
        }

        private static async Task<IResult> ReadAsync(
            string slug,
            [FromServices] IReadQueries read,
            ICurrentActor actor,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            (ArticleDetail Detail, int Version)? article = await read.FindArticleAsync(
                slug,
                ActorScope.Of(actor),
                RequestLanguage.Read(httpContext.Request.Headers.AcceptLanguage.ToString()),
                cancellationToken,
                actor.IsOwner);
            if (article is null)
            {
                return ProblemResults.From(httpContext, new ResultError(ResultErrorKind.NotFound, "news.article.not_found"));
            }

            return new ReadResult(article.Value.Detail, EntityTag.Format(article.Value.Version));
        }

        private static IResult? MissingVersion(HttpContext httpContext, out int version)
        {
            if (httpContext.Request.Headers.IfMatch.Count == 0)
            {
                version = 0;
                return ProblemResults.Status(
                    httpContext,
                    StatusCodes.Status428PreconditionRequired,
                    "news.precondition.required");
            }

            if (!EntityTag.TryParse(httpContext.Request.Headers.IfMatch.ToString(), out version))
            {
                return ProblemResults.Status(
                    httpContext,
                    StatusCodes.Status412PreconditionFailed,
                    "news.precondition.failed");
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

        private sealed class ReadResult : IResult
        {
            private readonly ArticleDetail _view;
            private readonly string _etag;

            public ReadResult(ArticleDetail view, string etag)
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