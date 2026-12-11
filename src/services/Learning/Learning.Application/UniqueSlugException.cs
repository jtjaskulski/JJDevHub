namespace Learning.Application
{
    public sealed class UniqueSlugException : Exception
    {
        public UniqueSlugException()
            : base("learning.slug.taken")
        {
        }
    }
}