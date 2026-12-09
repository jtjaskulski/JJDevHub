namespace Learning.Api.Endpoints
{
    public sealed class LearningExposeAll(bool enabled)
    {
        public bool Enabled { get; } = enabled;
    }
}