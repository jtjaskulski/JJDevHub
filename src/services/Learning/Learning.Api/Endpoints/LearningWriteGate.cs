namespace Learning.Api.Endpoints
{
    public sealed class LearningWriteGate(bool enabled)
    {
        public bool Enabled { get; } = enabled;
    }
}