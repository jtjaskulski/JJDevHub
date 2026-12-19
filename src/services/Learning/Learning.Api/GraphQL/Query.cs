using HotChocolate;

using Learning.Api.Auth;
using Learning.Api.Endpoints;
using Learning.Application.Ports;
using Learning.Application.ReadModels;

namespace Learning.Api.GraphQL
{
    public sealed class Query
    {
        public async Task<TechnologyNode?> GetTechnology(
            string slug,
            [Service] IReadQueries queries,
            [Service] IHttpContextAccessor http,
            CancellationToken cancellationToken)
        {
            TechnologyDetail? technology = await queries.FindTechnologyAsync(
                slug,
                RequestLanguage.Read(Accept(http)),
                cancellationToken);
            if (technology is null)
            {
                return null;
            }

            return new TechnologyNode(technology.Slug, technology.Name);
        }

        public async Task<LessonNode?> GetLesson(
            string slug,
            [Service] IReadQueries queries,
            [Service] ICurrentActor actor,
            [Service] IHttpContextAccessor http,
            CancellationToken cancellationToken)
        {
            string accept = Accept(http);
            (LessonDetail Detail, int Version)? lesson = await queries.FindLessonAsync(
                slug,
                ActorScope.Of(actor),
                RequestLanguage.Read(accept),
                cancellationToken);
            if (lesson is null)
            {
                throw GraphQlErrors.Of(accept, "learning.lesson.not_found");
            }

            LessonDetail detail = lesson.Value.Detail;
            return new LessonNode(detail.Slug, detail.Title, detail.CourseSlug ?? "");
        }

        private static string Accept(IHttpContextAccessor http)
        {
            return http.HttpContext?.Request.Headers.AcceptLanguage.ToString() ?? "";
        }
    }
}