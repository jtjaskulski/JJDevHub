using GreenDonut;

using Learning.Api.Endpoints;
using Learning.Application.ReadModels;

namespace Learning.Api.GraphQL
{
    public sealed class TechnologyBySlugLoader(
        IReadQueries queries,
        IHttpContextAccessor http,
        IBatchScheduler batchScheduler,
        DataLoaderOptions options)
        : BatchDataLoader<string, TechnologyNode?>(batchScheduler, options)
    {
        protected override async Task<IReadOnlyDictionary<string, TechnologyNode?>> LoadBatchAsync(
            IReadOnlyList<string> keys,
            CancellationToken cancellationToken)
        {
            var result = new Dictionary<string, TechnologyNode?>();
            foreach (string key in keys)
            {
                if (!result.ContainsKey(key))
                {
                    result.Add(key, null);
                }
            }

            if (keys.Count == 0)
            {
                return result;
            }

            IReadOnlyList<TechnologyDetail> rows = await queries.ListTechnologiesBySlugsAsync(
                keys,
                RequestLanguage.Read(Accept()),
                cancellationToken);
            foreach (TechnologyDetail row in rows)
            {
                if (!result.ContainsKey(row.Slug))
                {
                    continue;
                }

                result[row.Slug] = new TechnologyNode(row.Slug, row.Name);
            }

            return result;
        }

        private string Accept()
        {
            return http.HttpContext?.Request.Headers.AcceptLanguage.ToString() ?? "";
        }
    }
}