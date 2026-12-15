namespace Contact.Application.UseCases.Commands
{
    public sealed record ReceiveRecruiterInquiryCommand(string? Name, string? Email, string? Message);
}