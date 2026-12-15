namespace Contact.Api.Stream
{
    public sealed record SseSettings(int KeepAliveSeconds)
    {
        public static SseSettings Read(IConfiguration configuration)
        {
            int seconds = configuration.GetValue("Contact:SseKeepAliveSeconds", 15);
            if (seconds < 1)
            {
                throw new InvalidOperationException("Contact:SseKeepAliveSeconds musi być dodatnie.");
            }

            return new SseSettings(seconds);
        }
    }
}
