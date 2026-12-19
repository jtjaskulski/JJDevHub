using Contact.Application.Push;
using Contact.Contracts;

using JJDevHub.Shared.Kernel;

namespace Contact.Push.Tests
{
    internal static class PushSamples
    {
        public static PushFact Recruiter(Guid messageId, string name, string email, string message)
        {
            var fact = new RecruiterInquiryReceivedV1(messageId, name, email, message, DateTimeOffset.UtcNow);
            return new PushFact(messageId, EventName.For<RecruiterInquiryReceivedV1>(), ContractJson.Serialize(fact));
        }

        public static PushFact Student(Guid messageId, string? topic, string message)
        {
            var fact = new StudentInquiryReceivedV1(
                messageId,
                "student-1",
                "student@example.com",
                topic,
                message,
                DateTimeOffset.UtcNow);
            return new PushFact(messageId, EventName.For<StudentInquiryReceivedV1>(), ContractJson.Serialize(fact));
        }
    }
}