namespace Contact.Infrastructure.Persistence.Rows
{
    public sealed class IdempotencyKey
    {
        public IdempotencyKey(
            Guid id,
            string scope,
            string key,
            string requestHash,
            int statusCode,
            string responseBody,
            string? contentType,
            string? location,
            DateTimeOffset createdAt)
        {
            Id = id;
            Scope = scope;
            Key = key;
            RequestHash = requestHash;
            StatusCode = statusCode;
            ResponseBody = responseBody;
            ContentType = contentType;
            Location = location;
            CreatedAt = createdAt;
        }

        private IdempotencyKey()
        {
        }

        public Guid Id { get; private set; }

        public string Scope { get; private set; } = "";

        public string Key { get; private set; } = "";

        public string RequestHash { get; private set; } = "";

        public int StatusCode { get; private set; }

        public string ResponseBody { get; private set; } = "";

        public string? ContentType { get; private set; }

        public string? Location { get; private set; }

        public DateTimeOffset CreatedAt { get; private set; }
    }
}