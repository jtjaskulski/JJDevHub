namespace Contact.Application.Ports
{
    public sealed record FcmNotice(string Token, string Channel, string Kind, string Title, string Body, Guid InquiryId)
    {
        public override string ToString()
        {
            return Channel;
        }
    }
}