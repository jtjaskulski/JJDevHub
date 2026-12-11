namespace Identity.Api
{
    public sealed record OwnerCredential(string Email, string Password)
    {
        public override string ToString()
        {
            return "OwnerCredential { Email = " + Email + " }";
        }
    }
}