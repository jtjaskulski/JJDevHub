namespace Contact.Api.Endpoints
{
    public sealed record RecruiterInquiryBody(string? Name = null, string? Email = null, string? Message = null) : IInquiryBody;
}