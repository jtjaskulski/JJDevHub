namespace Contact.Infrastructure.Push
{
    public static class PushStartup
    {
        public const string MissingAccount = "Brak FCM_SERVICE_ACCOUNT_JSON.";

        public static ServiceAccount? RequireAccount(bool enabled, string? raw)
        {
            if (!enabled)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(raw))
            {
                throw new InvalidOperationException(MissingAccount);
            }

            return ServiceAccount.Parse(raw);
        }
    }
}