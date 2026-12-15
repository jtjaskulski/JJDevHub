using Contact.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Contact.Domain.Tests
{
    public sealed class InquiryTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Blank_message_returns_invalid()
        {
            Result<StudentInquiry> received = StudentInquiry.Receive("student-1", "student@example.com", null, "  ", Clock());

            received.IsSuccess.ShouldBeFalse();
            received.Error.Code.ShouldBe(InquiryRules.MessageBlank);
        }

        [Fact]
        public void Whitespace_message_returns_blank()
        {
            Result<RecruiterInquiry> received = RecruiterInquiry.Receive("Ada", "ada@example.com", "\n\t", Clock());

            received.IsSuccess.ShouldBeFalse();
            received.Error.Code.ShouldBe(InquiryRules.MessageBlank);
        }

        [Fact]
        public void Recruiter_email_without_at_returns_invalid()
        {
            Result<RecruiterInquiry> received = RecruiterInquiry.Receive("Ada", "ada.example.com", "Dzień dobry", Clock());

            received.IsSuccess.ShouldBeFalse();
            received.Error.Code.ShouldBe(InquiryRules.EmailInvalid);
        }

        [Fact]
        public void Recruiter_email_is_trimmed_and_lowercased()
        {
            Result<RecruiterInquiry> received = RecruiterInquiry.Receive(" Ada ", "  Ada@Example.com ", "Dzień dobry", Clock());

            received.IsSuccess.ShouldBeTrue();
            received.Value.Name.ShouldBe("Ada");
            received.Value.Email.ShouldBe("ada@example.com");
        }

        [Fact]
        public void Empty_topic_is_stored_as_absent()
        {
            Result<StudentInquiry> received = StudentInquiry.Receive("student-1", "student@example.com", "   ", "Treść", Clock());

            received.IsSuccess.ShouldBeTrue();
            received.Value.Topic.ShouldBeNull();
            received.Value.Message.ShouldBe("Treść");
        }

        [Fact]
        public void Message_over_max_returns_too_long()
        {
            string message = new('a', InquiryRules.MessageMax + 1);

            Result<StudentInquiry> received = StudentInquiry.Receive("student-1", "student@example.com", null, message, Clock());

            received.IsSuccess.ShouldBeFalse();
            received.Error.Code.ShouldBe(InquiryRules.MessageTooLong);
        }

        private static FakeTimeProvider Clock()
        {
            var clock = new FakeTimeProvider();
            clock.SetUtcNow(At);
            return clock;
        }
    }
}