namespace Learning.Application
{
    public sealed class UniqueSubjectException : Exception
    {
        public UniqueSubjectException()
            : base("learning.subject.taken")
        {
        }
    }
}
