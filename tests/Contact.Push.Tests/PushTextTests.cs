using Contact.Application.Push;

using Shouldly;

namespace Contact.Push.Tests
{
    public sealed class PushTextTests
    {
        [Fact]
        public void Long_body_is_cut_to_80()
        {
            string body = PushText.Recruiter("Ada", new string('a', 200));

            body.Length.ShouldBe(PushText.BodyMax);
        }

        [Fact]
        public void Recruiter_preview_omits_email_and_keeps_first_line()
        {
            Guid id = Guid.CreateVersion7();
            bool described = PushNoticeFactory.TryDescribe(
                PushSamples.Recruiter(id, "Ada", "secret-recruiter@example.com", "Cześć\nreszta"),
                out PushDraft? draft);

            described.ShouldBeTrue();
            draft.ShouldNotBeNull();
            draft.Body.ShouldBe("Ada: Cześć");
            draft.Body.ShouldNotContain("secret-recruiter@example.com");
            draft.Title.ShouldBe(PushChannels.RecruitersTitle);
        }

        [Fact]
        public void Student_preview_uses_topic_and_omits_email()
        {
            Guid id = Guid.CreateVersion7();
            bool described = PushNoticeFactory.TryDescribe(
                PushSamples.Student(id, "Temat", "Treść\ndalej"),
                out PushDraft? draft);

            described.ShouldBeTrue();
            draft.ShouldNotBeNull();
            draft.Body.ShouldBe("Temat");
            draft.Body.ShouldNotContain("student@example.com");
            draft.Channel.ShouldBe(PushChannels.Students);
        }
    }
}