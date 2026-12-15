namespace Contact.Infrastructure.Read
{
    public sealed record InquiryDelivery(
        Guid MessageId,
        string Key,
        string Type,
        string Payload,
        int SchemaVersion);
}
