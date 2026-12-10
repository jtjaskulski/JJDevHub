namespace Identity.Application
{
    public sealed class UniqueOwnerException : Exception
    {
        public UniqueOwnerException()
            : base("identity.owner.exists")
        {
        }
    }
}