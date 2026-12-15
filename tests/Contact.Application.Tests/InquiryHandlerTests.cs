using Contact.Application.Ports;
using Contact.Application.UseCases.Commands;
using Contact.Application.UseCases.Handlers;
using Contact.Contracts;
using Contact.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Contact.Application.Tests
{
    public sealed class InquiryHandlerTests
    {
        [Fact]
        public async Task Student_handler_rejects_non_student_actor()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create(student: false, email: "owner@example.com");

            Result<Guid> received = await harness.Student.HandleAsync(new ReceiveStudentInquiryCommand(null, "Cześć"), cancellationToken);

            received.IsSuccess.ShouldBeFalse();
            received.Error.Code.ShouldBe(InquiryRules.StudentForbidden);
            harness.Inquiries.Students.ShouldBeEmpty();
            harness.Outbox.Messages.ShouldBeEmpty();
            harness.Unit.Saves.ShouldBe(0);
        }

        [Fact]
        public async Task Student_handler_copies_email_from_actor()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create(student: true, email: "student@example.com");

            Result<Guid> received = await harness.Student.HandleAsync(
                new ReceiveStudentInquiryCommand("Temat", "Treść"),
                cancellationToken);

            received.IsSuccess.ShouldBeTrue();
            harness.Inquiries.Students.Count.ShouldBe(1);
            harness.Inquiries.Students[0].Email.ShouldBe("student@example.com");
            harness.Inquiries.Students[0].StudentId.ShouldBe("student-1");
            harness.Inquiries.Students[0].Id.ShouldBe(received.Value);
        }

        [Fact]
        public async Task Student_handler_missing_email_writes_nothing()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create(student: true, email: "  ");

            Result<Guid> received = await harness.Student.HandleAsync(new ReceiveStudentInquiryCommand(null, "Treść"), cancellationToken);

            received.IsSuccess.ShouldBeFalse();
            received.Error.Code.ShouldBe(InquiryRules.EmailMissing);
            harness.Inquiries.Students.ShouldBeEmpty();
            harness.Outbox.Messages.ShouldBeEmpty();
        }

        [Fact]
        public async Task Student_handler_writes_row_and_outbox_in_one_save()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create(student: true, email: "student@example.com");

            Result<Guid> received = await harness.Student.HandleAsync(new ReceiveStudentInquiryCommand("Temat", "Treść"), cancellationToken);

            received.IsSuccess.ShouldBeTrue();
            harness.Unit.Saves.ShouldBe(1);
            harness.Outbox.Messages.Count.ShouldBe(1);
            OutboxMessage message = harness.Outbox.Messages[0];
            message.Type.ShouldBe("contact.student-inquiry-received.v1");
            message.Topic.ShouldBe(KafkaTopics.Integration);
            message.MessageId.ShouldBe(received.Value);
            message.Key.ShouldBe(received.Value.ToString("D"));
            string json = ContractJson.Serialize(message.Payload);
            json.ShouldNotContain("password");
            json.ShouldNotContain("token");
        }

        [Fact]
        public async Task Recruiter_handler_writes_recruiter_type_without_student_id()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create(student: true, email: "student@example.com");

            Result<Guid> received = await harness.Recruiter.HandleAsync(
                new ReceiveRecruiterInquiryCommand("Ada", "Ada@Example.com", "Dzień dobry"),
                cancellationToken);

            received.IsSuccess.ShouldBeTrue();
            harness.Unit.Saves.ShouldBe(1);
            harness.Inquiries.Recruiters.Count.ShouldBe(1);
            harness.Inquiries.Recruiters[0].Email.ShouldBe("ada@example.com");
            OutboxMessage message = harness.Outbox.Messages[0];
            message.Type.ShouldBe("contact.recruiter-inquiry-received.v1");
            message.Key.ShouldBe(received.Value.ToString("D"));
            string json = ContractJson.Serialize(message.Payload);
            json.ShouldNotContain("studentId");
            json.ShouldNotContain("password");
            json.ShouldNotContain("token");
        }

        private sealed class Harness
        {
            private Harness(ReceiveStudentInquiryHandler student, ReceiveRecruiterInquiryHandler recruiter, InquiryBook inquiries, OutboxBook outbox, SaveBook unit)
            {
                Student = student;
                Recruiter = recruiter;
                Inquiries = inquiries;
                Outbox = outbox;
                Unit = unit;
            }

            public ReceiveStudentInquiryHandler Student { get; }

            public ReceiveRecruiterInquiryHandler Recruiter { get; }

            public InquiryBook Inquiries { get; }

            public OutboxBook Outbox { get; }

            public SaveBook Unit { get; }

            public static Harness Create(bool student, string email)
            {
                var clock = new FakeTimeProvider();
                clock.SetUtcNow(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));
                var inquiries = new InquiryBook();
                var outbox = new OutboxBook();
                var unit = new SaveBook();
                var correlation = new FixedCorrelation();
                var actor = new Actor(student, "student-1", email);
                return new Harness(
                    new ReceiveStudentInquiryHandler(actor, inquiries, outbox, unit, correlation, clock),
                    new ReceiveRecruiterInquiryHandler(inquiries, outbox, unit, correlation, clock),
                    inquiries,
                    outbox,
                    unit);
            }
        }

        private sealed class Actor(bool student, string name, string email) : ICurrentActor
        {
            public string Name { get; } = name;

            public bool IsStudent { get; } = student;

            public string Email { get; } = email;
        }

        private sealed class FixedCorrelation : ICorrelationId
        {
            public string Current => "corr-1";
        }

        private sealed class InquiryBook : IStudentInquiryRepository, IRecruiterInquiryRepository
        {
            public List<StudentInquiry> Students { get; } = [];

            public List<RecruiterInquiry> Recruiters { get; } = [];

            public Task AddAsync(StudentInquiry inquiry, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Students.Add(inquiry);
                return Task.CompletedTask;
            }

            public Task AddAsync(RecruiterInquiry inquiry, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Recruiters.Add(inquiry);
                return Task.CompletedTask;
            }
        }

        private sealed class OutboxBook : IOutbox
        {
            public List<OutboxMessage> Messages { get; } = [];

            public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Messages.Add(message);
                return Task.CompletedTask;
            }
        }

        private sealed class SaveBook : IUnitOfWork
        {
            public int Saves { get; private set; }

            public Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Saves++;
                return Task.CompletedTask;
            }
        }
    }
}