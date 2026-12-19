using HotChocolate;
using HotChocolate.Types;

namespace Learning.Api.GraphQL
{
    [ExtendObjectType<TechnologyNode>]
    public sealed class TechnologyNodeExtensions
    {
        public async Task<IReadOnlyList<CourseNode>> GetCourses(
            [Parent] TechnologyNode technology,
            [Service] CourseByTechnologyLoader loader,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<CourseNode>? courses = await loader.LoadAsync(technology.Slug, cancellationToken);
            if (courses is null)
            {
                return [];
            }

            return courses;
        }
    }
}