using GreenDonut;

using Learning.Api.Auth;
using Learning.Api.Endpoints;
using Learning.Application.Ports;
using Learning.Application.ReadModels;

namespace Learning.Api.GraphQL
{
    public sealed class CourseByTechnologyLoader(
        IReadQueries queries,
        IHttpContextAccessor http,
        ICurrentActor actor,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : BatchDataLoader<string, IReadOnlyList<CourseNode>>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<string, IReadOnlyList<CourseNode>>> LoadBatchAsync(
            IReadOnlyList<string> keys,
            CancellationToken cancellationToken)
        {
            var grouped = new Dictionary<string, List<CourseNode>>();
            foreach (string key in keys)
            {
                if (!grouped.ContainsKey(key))
                {
                    grouped.Add(key, []);
                }
            }

            if (keys.Count == 0)
            {
                return Copy(grouped);
            }

            IReadOnlyList<CourseByTechnology> rows = await queries.ListCoursesByTechnologiesAsync(
                keys,
                ActorScope.Of(actor),
                RequestLanguage.Read(Accept()),
                cancellationToken);
            foreach (CourseByTechnology row in rows)
            {
                if (!grouped.TryGetValue(row.TechnologySlug, out List<CourseNode>? courses))
                {
                    continue;
                }

                courses.Add(new CourseNode(row.Slug, row.Title, row.Visibility, row.LessonCount, row.TechnologySlug));
            }

            return Copy(grouped);
        }

        private string Accept()
        {
            return http.HttpContext?.Request.Headers.AcceptLanguage.ToString() ?? "";
        }

        private static Dictionary<string, IReadOnlyList<CourseNode>> Copy(Dictionary<string, List<CourseNode>> grouped)
        {
            var result = new Dictionary<string, IReadOnlyList<CourseNode>>(grouped.Count);
            foreach (KeyValuePair<string, List<CourseNode>> pair in grouped)
            {
                result[pair.Key] = pair.Value;
            }

            return result;
        }
    }
}