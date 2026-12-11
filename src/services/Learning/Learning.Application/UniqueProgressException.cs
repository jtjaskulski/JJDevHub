namespace Learning.Application
{
    public sealed class UniqueProgressException : Exception
    {
        public UniqueProgressException()
            : base("learning.progress.conflict")
        {
        }
    }
}