using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Contact.Contracts;

using JJDevHub.Shared.Kernel;

namespace Contact.Api.Stream
{
    public static class InquiryNotices
    {
        public static InquiryNotice? Read(string type, string payload)
        {
            if (type == EventName.For<StudentInquiryReceivedV1>())
            {
                return Student(payload);
            }

            if (type == EventName.For<RecruiterInquiryReceivedV1>())
            {
                return Recruiter(payload);
            }

            return null;
        }

        private static InquiryNotice? Student(string payload)
        {
            StudentInquiryReceivedV1? fact = Deserialize(payload, ContractJsonContext.Default.StudentInquiryReceivedV1);
            if (fact is null || fact.InquiryId == Guid.Empty || string.IsNullOrWhiteSpace(fact.Email))
            {
                return null;
            }

            return new InquiryNotice("student", fact.InquiryId, fact.Email);
        }

        private static InquiryNotice? Recruiter(string payload)
        {
            RecruiterInquiryReceivedV1? fact = Deserialize(payload, ContractJsonContext.Default.RecruiterInquiryReceivedV1);
            if (fact is null || fact.InquiryId == Guid.Empty || string.IsNullOrWhiteSpace(fact.Name))
            {
                return null;
            }

            return new InquiryNotice("recruiter", fact.InquiryId, fact.Name);
        }

        private static T? Deserialize<T>(string payload, JsonTypeInfo<T> info)
            where T : class
        {
            try
            {
                return JsonSerializer.Deserialize(payload, info);
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
