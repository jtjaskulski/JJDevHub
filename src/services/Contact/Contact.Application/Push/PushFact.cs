namespace Contact.Application.Push
{
    public sealed record PushFact(Guid MessageId, string Type, string Payload);
}