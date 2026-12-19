using JJDevHub.Auth;

namespace Learning.Api.Endpoints
{
    public static class LearningEndpoints
    {
        public static void Map(WebApplication app)
        {
            RouteGroupBuilder catalog = app.MapGroup(string.Empty);
            catalog.RequireAuthorization(AuthRules.Owner);
            RouteGroupBuilder posts = catalog.MapGroup(string.Empty);
            posts.AddEndpointFilter<IdempotencyFilter>();
            CategoryEndpoints.Map(posts);
            TechnologyEndpoints.Map(posts);
            CourseEndpoints.MapPosts(posts);
            LessonEndpoints.MapPosts(posts);
            CourseEndpoints.MapRevision(catalog);
            LessonEndpoints.MapRevision(catalog);
            LessonEndpoints.MapCompletion(app);
            CourseEndpoints.MapRead(app);
            LessonEndpoints.MapRead(app);
            TechnologyEndpoints.MapRead(app);
        }
    }
}