namespace Learning.Api.Tests
{
    public sealed class CourseReadCounter
    {
        public int Count { get; private set; }

        public void Increment()
        {
            Count++;
        }

        public void Reset()
        {
            Count = 0;
        }
    }
}