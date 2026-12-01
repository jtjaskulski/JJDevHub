namespace Learning.Api.Endpoints
{
    public static class LearningEndpoints
    {
        public static void Map(WebApplication app)
        {
            RouteGroupBuilder writes = app.MapGroup(string.Empty);
            writes.AddEndpointFilter<WritesEnabledFilter>();
            RouteGroupBuilder posts = writes.MapGroup(string.Empty);
            posts.AddEndpointFilter<IdempotencyFilter>();
            TechnologyEndpoints.Map(posts);
            CourseEndpoints.MapPosts(posts);
            LessonEndpoints.Map(posts);
            CourseEndpoints.MapRevision(writes);
            CourseEndpoints.MapRead(app);
        }
    }
}