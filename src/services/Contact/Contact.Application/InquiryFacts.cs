using System.Diagnostics;

using Contact.Application.Ports;
using Contact.Contracts;
using Contact.Domain;

using JJDevHub.Shared.Kernel;

namespace Contact.Application
{
    public static class InquiryFacts
    {
        public static OutboxMessage Student(StudentInquiry inquiry, string? correlationId)
        {
            var payload = new StudentInquiryReceivedV1(
                inquiry.Id,
                inquiry.StudentId,
                inquiry.Email,
                inquiry.Topic,
                inquiry.Message,
                inquiry.CreatedAt);
            return Pack(
                inquiry.Id,
                inquiry.CreatedAt,
                payload,
                EventName.For<StudentInquiryReceivedV1>(),
                EventName.SchemaVersion<StudentInquiryReceivedV1>(),
                correlationId);
        }

        public static OutboxMessage Recruiter(RecruiterInquiry inquiry, string? correlationId)
        {
            var payload = new RecruiterInquiryReceivedV1(
                inquiry.Id,
                inquiry.Name,
                inquiry.Email,
                inquiry.Message,
                inquiry.CreatedAt);
            return Pack(
                inquiry.Id,
                inquiry.CreatedAt,
                payload,
                EventName.For<RecruiterInquiryReceivedV1>(),
                EventName.SchemaVersion<RecruiterInquiryReceivedV1>(),
                correlationId);
        }

        private static OutboxMessage Pack(
            Guid inquiryId,
            DateTimeOffset occurredAt,
            object payload,
            string type,
            int schemaVersion,
            string? correlationId)
        {
            string? correlation = string.IsNullOrWhiteSpace(correlationId) ? null : correlationId;
            return new OutboxMessage(
                inquiryId,
                KafkaTopics.Integration,
                inquiryId.ToString("D"),
                type,
                schemaVersion,
                payload,
                correlation,
                Activity.Current?.Id,
                occurredAt);
        }
    }
}