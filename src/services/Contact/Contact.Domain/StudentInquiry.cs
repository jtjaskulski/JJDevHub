using JJDevHub.Shared.Kernel;

namespace Contact.Domain
{
    public sealed class StudentInquiry : Entity
    {
        private StudentInquiry(
            Guid id,
            string studentId,
            string email,
            string? topic,
            string message,
            DateTimeOffset createdAt)
            : base(id)
        {
            StudentId = studentId;
            Email = email;
            Topic = topic;
            Message = message;
            CreatedAt = createdAt;
        }

        private StudentInquiry()
            : base(Guid.Empty)
        {
            StudentId = "";
            Email = "";
            Message = "";
        }

        public string StudentId { get; private set; }

        public string Email { get; private set; }

        public string? Topic { get; private set; }

        public string Message { get; private set; }

        public DateTimeOffset CreatedAt { get; private set; }

        public static Result<StudentInquiry> Receive(
            string? studentId,
            string? email,
            string? topic,
            string? message,
            TimeProvider clock)
        {
            if (string.IsNullOrWhiteSpace(studentId))
            {
                return Result<StudentInquiry>.Fail(ResultErrorKind.Forbidden, InquiryRules.StudentForbidden);
            }

            Result<string> emailResult = InquiryRules.Email(email);
            if (!emailResult.IsSuccess)
            {
                return Result<StudentInquiry>.Fail(emailResult.Error);
            }

            Result<string?> topicResult = InquiryRules.Topic(topic);
            if (!topicResult.IsSuccess)
            {
                return Result<StudentInquiry>.Fail(topicResult.Error);
            }

            Result<string> messageResult = InquiryRules.Message(message);
            if (!messageResult.IsSuccess)
            {
                return Result<StudentInquiry>.Fail(messageResult.Error);
            }

            var inquiry = new StudentInquiry(
                Guid.CreateVersion7(),
                studentId.Trim(),
                emailResult.Value,
                topicResult.Value,
                messageResult.Value,
                clock.GetUtcNow());
            return Result<StudentInquiry>.Ok(inquiry);
        }
    }
}