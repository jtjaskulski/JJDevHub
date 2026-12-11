namespace Identity.Application
{
    public sealed class UniqueEmailException : Exception
    {
        public UniqueEmailException()
            : base("identity.email.taken")
        {
        }
    }
}