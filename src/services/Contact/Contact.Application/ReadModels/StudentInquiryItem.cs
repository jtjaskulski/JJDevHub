namespace Contact.Application.ReadModels
{
    public sealed record StudentInquiryItem(
        Guid Id,
        string StudentId,
        string Email,
        string? Topic,
        string Message,
        DateTimeOffset OccurredAt);
}
