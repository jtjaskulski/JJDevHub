namespace Contact.Application.ReadModels
{
    public sealed record RecruiterInquiryItem(
        Guid Id,
        string Name,
        string Email,
        string Message,
        DateTimeOffset OccurredAt);
}
