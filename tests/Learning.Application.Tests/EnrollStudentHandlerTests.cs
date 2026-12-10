using JJDevHub.Shared.Kernel;

using Learning.Application;
using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Application.UseCases.Handlers;
using Learning.Contracts;
using Learning.Contracts.Enrollment;
using Learning.Domain;

using Shouldly;

namespace Learning.Application.Tests
{
    public sealed class EnrollStudentHandlerTests
    {
        [Fact]
        public async Task Empty_subject_publishes_rejection_without_enrollment()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();

            Result result = await harness.Handler.HandleAsync(Command(Guid.CreateVersion7(), ""), cancellationToken);

            result.IsSuccess.ShouldBeTrue();
            harness.Enrollments.Count.ShouldBe(0);
            harness.Outbox.Messages.Count.ShouldBe(1);
            harness.Outbox.Messages[0].Type.ShouldBe(EventName.For<EnrollmentRejectedV1>());
        }

        [Fact]
        public async Task Save_failure_does_not_enqueue_rejection()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var enrollments = new MemoryEnrollments();
            var outbox = new RecordingOutbox();
            var handler = new EnrollStudentHandler(
                enrollments,
                new MemoryInbox(),
                outbox,
                new ThrowingUnitOfWork(),
                new MemoryWorkScope(),
                TimeProvider.System);

            await Should.ThrowAsync<InvalidOperationException>(() => handler.HandleAsync(Command(Guid.CreateVersion7(), "student-1"), cancellationToken));

            foreach (OutboxMessage message in outbox.Messages)
            {
                message.Type.Contains("rejected", StringComparison.Ordinal).ShouldBeFalse();
            }
        }

        [Fact]
        public async Task Duplicate_message_does_not_insert_second_enrollment()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            Guid messageId = Guid.CreateVersion7();

            Result first = await harness.Handler.HandleAsync(Command(messageId, "student-1"), cancellationToken);
            Result second = await harness.Handler.HandleAsync(Command(messageId, "student-1"), cancellationToken);

            first.IsSuccess.ShouldBeTrue();
            second.IsSuccess.ShouldBeTrue();
            harness.Enrollments.Count.ShouldBe(1);
            harness.Outbox.Messages.Count.ShouldBe(1);
            harness.Outbox.Messages[0].Type.ShouldBe(EventName.For<EnrollmentConfirmedV1>());
        }

        [Fact]
        public async Task Existing_subject_confirms_without_a_second_row()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            await harness.Handler.HandleAsync(Command(Guid.CreateVersion7(), "student-1"), cancellationToken);

            Result again = await harness.Handler.HandleAsync(Command(Guid.CreateVersion7(), "student-1"), cancellationToken);

            again.IsSuccess.ShouldBeTrue();
            harness.Enrollments.Count.ShouldBe(1);
            harness.Outbox.Messages[^1].Type.ShouldBe(EventName.For<EnrollmentConfirmedV1>());
        }

        private static EnrollStudentCommand Command(Guid messageId, string subject)
        {
            return new EnrollStudentCommand(messageId, Guid.CreateVersion7(), subject, null);
        }

        private sealed class Harness
        {
            private Harness(EnrollStudentHandler handler, MemoryEnrollments enrollments, RecordingOutbox outbox)
            {
                Handler = handler;
                Enrollments = enrollments;
                Outbox = outbox;
            }

            public EnrollStudentHandler Handler { get; }

            public MemoryEnrollments Enrollments { get; }

            public RecordingOutbox Outbox { get; }

            public static Harness Create()
            {
                var enrollments = new MemoryEnrollments();
                var outbox = new RecordingOutbox();
                var handler = new EnrollStudentHandler(
                    enrollments,
                    new MemoryInbox(),
                    outbox,
                    new SavingUnitOfWork(),
                    new MemoryWorkScope(),
                    TimeProvider.System);
                return new Harness(handler, enrollments, outbox);
            }
        }

        private sealed class MemoryEnrollments : IEnrollmentRepository
        {
            private readonly List<Enrollment> _rows = [];

            public int Count => _rows.Count;

            public Task AddAsync(Enrollment enrollment, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (Enrollment row in _rows)
                {
                    if (row.Subject == enrollment.Subject)
                    {
                        throw new UniqueSubjectException();
                    }
                }

                _rows.Add(enrollment);
                return Task.CompletedTask;
            }

            public Task<Enrollment?> FindBySubjectAsync(string subject, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Enrollment? found = null;
                foreach (Enrollment row in _rows)
                {
                    if (row.Subject == subject)
                    {
                        found = row;
                    }
                }

                return Task.FromResult(found);
            }
        }

        private sealed class RecordingOutbox : IOutbox
        {
            public List<OutboxMessage> Messages { get; } = [];

            public Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Messages.Add(message);
                return Task.CompletedTask;
            }
        }

        private sealed class MemoryInbox : IInbox
        {
            private readonly HashSet<Guid> _seen = [];

            public Task<bool> TryRegisterAsync(string consumer, Guid messageId, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult(_seen.Add(messageId));
            }
        }

        private sealed class SavingUnitOfWork : IUnitOfWork
        {
            public Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }
        }

        private sealed class ThrowingUnitOfWork : IUnitOfWork
        {
            public Task SaveChangesAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                throw new InvalidOperationException("baza nie odpowiada");
            }
        }

        private sealed class MemoryWorkScope : IWorkScope
        {
            public Task<IWork> BeginAsync(CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return Task.FromResult<IWork>(new Work());
            }

            private sealed class Work : IWork
            {
                public Task CommitAsync(CancellationToken cancellationToken)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return Task.CompletedTask;
                }

                public ValueTask DisposeAsync()
                {
                    return ValueTask.CompletedTask;
                }
            }
        }
    }
}
