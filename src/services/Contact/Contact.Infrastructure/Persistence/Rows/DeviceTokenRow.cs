namespace Contact.Infrastructure.Persistence.Rows
{
    public sealed class DeviceTokenRow
    {
        public DeviceTokenRow(string token, string ownerSub, string platform, DateTimeOffset registeredAt)
        {
            Token = token;
            OwnerSub = ownerSub;
            Platform = platform;
            RegisteredAt = registeredAt;
        }

        private DeviceTokenRow()
        {
        }

        public string Token { get; private set; } = "";

        public string OwnerSub { get; private set; } = "";

        public string Platform { get; private set; } = "";

        public DateTimeOffset RegisteredAt { get; private set; }

        public void Reassign(string ownerSub, string platform, DateTimeOffset registeredAt)
        {
            OwnerSub = ownerSub;
            Platform = platform;
            RegisteredAt = registeredAt;
        }
    }
}