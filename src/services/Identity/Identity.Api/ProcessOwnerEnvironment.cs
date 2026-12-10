namespace Identity.Api
{
    public sealed class ProcessOwnerEnvironment : IOwnerEnvironment
    {
        public OwnerCredential? Read()
        {
            string email = Environment.GetEnvironmentVariable("OWNER_EMAIL") ?? "";
            string password = Environment.GetEnvironmentVariable("OWNER_PASSWORD") ?? "";
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return null;
            }

            return new OwnerCredential(email, password);
        }
    }
}