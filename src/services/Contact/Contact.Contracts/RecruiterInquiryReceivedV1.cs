using JJDevHub.Shared.Kernel;

namespace Contact.Contracts
{
    [EventName("contact.recruiter-inquiry-received.v1")]
    public sealed record RecruiterInquiryReceivedV1(
        Guid InquiryId,
        string Name,
        string Email,
        string Message,
        DateTimeOffset OccurredAt);
}