using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Contact.Contracts;

using JJDevHub.Shared.Kernel;

namespace Contact.Application.Push
{
    public static class PushNoticeFactory
    {
        private static readonly string StudentType = EventName.For<StudentInquiryReceivedV1>();

        private static readonly string RecruiterType = EventName.For<RecruiterInquiryReceivedV1>();

        public static bool TryDescribe(PushFact fact, out PushDraft? draft)
        {
            if (fact.Type == StudentType)
            {
                return TryStudent(fact.Payload, out draft);
            }

            if (fact.Type == RecruiterType)
            {
                return TryRecruiter(fact.Payload, out draft);
            }

            draft = null;
            return false;
        }

        private static bool TryStudent(string payload, out PushDraft? draft)
        {
            draft = null;
            StudentInquiryReceivedV1? parsed = Read(payload, ContractJsonContext.Default.StudentInquiryReceivedV1);
            if (parsed is null || parsed.InquiryId == Guid.Empty || string.IsNullOrWhiteSpace(parsed.Message))
            {
                return false;
            }

            draft = new PushDraft(
                PushChannels.Students,
                PushChannels.StudentKind,
                PushChannels.StudentsTitle,
                PushText.Student(parsed.Topic, parsed.Message),
                parsed.InquiryId);
            return true;
        }

        private static bool TryRecruiter(string payload, out PushDraft? draft)
        {
            draft = null;
            RecruiterInquiryReceivedV1? parsed = Read(payload, ContractJsonContext.Default.RecruiterInquiryReceivedV1);
            if (parsed is null || parsed.InquiryId == Guid.Empty || string.IsNullOrWhiteSpace(parsed.Name) || string.IsNullOrWhiteSpace(parsed.Message))
            {
                return false;
            }

            draft = new PushDraft(
                PushChannels.Recruiters,
                PushChannels.RecruiterKind,
                PushChannels.RecruitersTitle,
                PushText.Recruiter(parsed.Name, parsed.Message),
                parsed.InquiryId);
            return true;
        }

        private static T? Read<T>(string payload, JsonTypeInfo<T> info)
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