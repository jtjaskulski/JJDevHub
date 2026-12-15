namespace Contact.Application.UseCases.Commands
{
    public sealed record ReceiveStudentInquiryCommand(string? Topic, string? Message);
}