using Contact.Application.Ports;

namespace Contact.Application.Push
{
    public sealed record PushDraft(string Channel, string Kind, string Title, string Body, Guid InquiryId)
    {
        public FcmNotice For(string token)
        {
            return new FcmNotice(token, Channel, Kind, Title, Body, InquiryId);
        }
    }
}