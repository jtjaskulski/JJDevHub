namespace Learning.Application
{
    public sealed class UniqueOrderException : Exception
    {
        public UniqueOrderException()
            : base("learning.lesson.order_taken")
        {
        }
    }
}