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
            CategoryEndpoints.Map(posts);
            TechnologyEndpoints.Map(posts);
            CourseEndpoints.MapPosts(posts);
            LessonEndpoints.MapPosts(posts);
            CourseEndpoints.MapRevision(writes);
            LessonEndpoints.MapRevision(writes);
            LessonEndpoints.MapCompletion(writes);
            CourseEndpoints.MapRead(app);
            LessonEndpoints.MapRead(app);
        }
    }
}