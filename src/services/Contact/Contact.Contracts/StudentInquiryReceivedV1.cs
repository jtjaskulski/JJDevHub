using JJDevHub.Shared.Kernel;

namespace Contact.Contracts
{
    [EventName("contact.student-inquiry-received.v1")]
    public sealed record StudentInquiryReceivedV1(
        Guid InquiryId,
        string StudentId,
        string Email,
        string? Topic,
        string Message,
        DateTimeOffset OccurredAt);
}