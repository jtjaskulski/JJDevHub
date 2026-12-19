using JJDevHub.Shared.Kernel;

namespace Contact.Domain
{
    public sealed class RecruiterInquiry : Entity
    {
        private RecruiterInquiry(Guid id, string name, string email, string message, DateTimeOffset createdAt)
            : base(id)
        {
            Name = name;
            Email = email;
            Message = message;
            CreatedAt = createdAt;
        }

        private RecruiterInquiry()
            : base(Guid.Empty)
        {
            Name = "";
            Email = "";
            Message = "";
        }

        public string Name { get; private set; }

        public string Email { get; private set; }

        public string Message { get; private set; }

        public DateTimeOffset CreatedAt { get; private set; }

        public static Result<RecruiterInquiry> Receive(string? name, string? email, string? message, TimeProvider clock)
        {
            Result<string> nameResult = InquiryRules.Name(name);
            if (!nameResult.IsSuccess)
            {
                return Result<RecruiterInquiry>.Fail(nameResult.Error);
            }

            Result<string> emailResult = InquiryRules.Email(email);
            if (!emailResult.IsSuccess)
            {
                return Result<RecruiterInquiry>.Fail(emailResult.Error);
            }

            Result<string> messageResult = InquiryRules.Message(message);
            if (!messageResult.IsSuccess)
            {
                return Result<RecruiterInquiry>.Fail(messageResult.Error);
            }

            var inquiry = new RecruiterInquiry(
                Guid.CreateVersion7(),
                nameResult.Value,
                emailResult.Value,
                messageResult.Value,
                clock.GetUtcNow());
            return Result<RecruiterInquiry>.Ok(inquiry);
        }
    }
}