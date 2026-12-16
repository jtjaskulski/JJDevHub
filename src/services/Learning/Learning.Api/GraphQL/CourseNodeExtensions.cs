using HotChocolate;
using HotChocolate.Types;

namespace Learning.Api.GraphQL
{
    [ExtendObjectType<CourseNode>]
    public sealed class CourseNodeExtensions
    {
        public async Task<TechnologyNode?> GetTechnology(
            [Parent] CourseNode course,
            [Service] TechnologyBySlugLoader loader,
            CancellationToken cancellationToken)
        {
            return await loader.LoadAsync(course.TechnologySlug, cancellationToken);
        }
    }
}