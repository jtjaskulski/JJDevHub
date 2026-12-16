using System.Text.Json;

using HotChocolate;
using HotChocolate.Authorization;

using JJDevHub.Auth;
using JJDevHub.Shared.Kernel;

using Learning.Api.Endpoints;
using Learning.Application;
using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Domain;

namespace Learning.Api.GraphQL
{
    public sealed class Mutation
    {
        private const string PublishCourseScope = "publish-course";

        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        [Authorize(Policy = AuthRules.Owner)]
        public async Task<PublishCoursePayload> PublishCourse(
            string slug,
            string technologySlug,
            string titlePl,
            string titleEn,
            string visibility,
            string? idempotencyKey,
            [Service] PublishCourseHandler handler,
            [Service] IIdempotencyStore store,
            [Service] ICourseRepository courses,
            [Service] ICorrelationId correlationId,
            [Service] IHttpContextAccessor http,
            CancellationToken cancellationToken)
        {
            if (!IdempotencyHash.TryNormalize(idempotencyKey, out string key))
            {
                throw GraphQlErrors.Of(Accept(http), "learning.idempotency.required");
            }

            var request = new PublishCourseRequest(slug, technologySlug, titlePl, titleEn, visibility);
            string hash = IdempotencyHash.Of(request);
            await using IIdempotencyLock lease = await store.AcquireAsync(PublishCourseScope, key, cancellationToken);
            if (lease.Existing is IdempotencyEntry existing)
            {
                return await ReplayAsync(lease, existing, hash, courses, http, cancellationToken);
            }

            Result<Guid> published = await handler.HandleAsync(
                new PublishCourseCommand(slug, technologySlug, titlePl, titleEn, visibility),
                cancellationToken);
            if (!published.IsSuccess)
            {
                await RememberFailureAsync(lease, published.Error, hash, correlationId, http, cancellationToken);
                throw GraphQlErrors.Of(Accept(http), published.Error.Code);
            }

            await lease.SaveAsync(
                new IdempotencyEntry(StatusCodes.Status201Created, "", null, "/courses/" + request.Slug, hash),
                cancellationToken);
            return new PublishCoursePayload(published.Value);
        }

        private static async Task<PublishCoursePayload> ReplayAsync(
            IIdempotencyLock lease,
            IdempotencyEntry existing,
            string hash,
            ICourseRepository courses,
            IHttpContextAccessor http,
            CancellationToken cancellationToken)
        {
            await lease.CompleteAsync(cancellationToken);
            if (!string.Equals(existing.RequestHash, hash, StringComparison.Ordinal))
            {
                throw GraphQlErrors.Of(Accept(http), "learning.idempotency.mismatch");
            }

            if (Guid.TryParse(existing.Body, out Guid id))
            {
                return new PublishCoursePayload(id);
            }

            if (TryCourseSlug(existing.Location, out string courseSlug) && string.IsNullOrEmpty(existing.Body))
            {
                Course? course = await courses.GetBySlugAsync(courseSlug, cancellationToken);
                if (course is null)
                {
                    throw GraphQlErrors.Of(Accept(http), "learning.course.missing");
                }

                return new PublishCoursePayload(course.Id);
            }

            if (TryProblemCode(existing.Body, out string code))
            {
                throw GraphQlErrors.Of(Accept(http), code);
            }

            throw GraphQlErrors.Of(Accept(http), "learning.idempotency.mismatch");
        }

        private static async Task RememberFailureAsync(
            IIdempotencyLock lease,
            ResultError error,
            string hash,
            ICorrelationId correlationId,
            IHttpContextAccessor http,
            CancellationToken cancellationToken)
        {
            int status = ProblemDetailsMapper.StatusOf(error.Kind);
            if (status is < 400 or >= 500)
            {
                return;
            }

            ProblemDocument document = ProblemDetailsMapper.Create(error, Accept(http), correlationId.Current);
            string body = JsonSerializer.Serialize(document, Json);
            await lease.SaveAsync(
                new IdempotencyEntry(status, body, "application/problem+json", null, hash),
                cancellationToken);
        }

        private static bool TryCourseSlug(string? location, out string slug)
        {
            slug = "";
            const string prefix = "/courses/";
            if (string.IsNullOrWhiteSpace(location) || !location.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            slug = location[prefix.Length..];
            return slug.Length > 0 && !slug.Contains('/');
        }

        private static bool TryProblemCode(string body, out string code)
        {
            code = "";
            if (string.IsNullOrWhiteSpace(body) || !body.TrimStart().StartsWith('{'))
            {
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(body);
                if (!document.RootElement.TryGetProperty("type", out JsonElement type))
                {
                    return false;
                }

                string? value = type.GetString();
                if (string.IsNullOrWhiteSpace(value))
                {
                    return false;
                }

                code = value;
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static string Accept(IHttpContextAccessor http)
        {
            return http.HttpContext?.Request.Headers.AcceptLanguage.ToString() ?? "";
        }
    }
}