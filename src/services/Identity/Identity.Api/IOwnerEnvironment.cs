namespace Identity.Api
{
    public interface IOwnerEnvironment
    {
        OwnerCredential? Read();
    }
}