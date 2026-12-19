namespace Contact.Api.Endpoints
{
    public sealed record StudentInquiryBody(string? Message = null, string? Topic = null) : IInquiryBody;
}