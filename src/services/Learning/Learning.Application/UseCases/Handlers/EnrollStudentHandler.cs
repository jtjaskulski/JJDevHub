using JJDevHub.Shared.Kernel;

using Learning.Application.Ports;
using Learning.Application.UseCases.Commands;
using Learning.Contracts;
using Learning.Contracts.Enrollment;
using Learning.Domain;

namespace Learning.Application.UseCases.Handlers
{
    public sealed class EnrollStudentHandler(
        IEnrollmentRepository enrollments,
        IInbox inbox,
        IOutbox outbox,
        IUnitOfWork unitOfWork,
        IWorkScope workScope,
        TimeProvider clock)
    {
        public const string ConsumerName = "learning-enrollment";

        public async Task<Result> HandleAsync(EnrollStudentCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            await using IWork work = await workScope.BeginAsync(cancellationToken);
            bool fresh = await inbox.TryRegisterAsync(ConsumerName, command.MessageId, cancellationToken);
            if (!fresh)
            {
                await work.CommitAsync(cancellationToken);
                return Result.Ok();
            }

            if (string.IsNullOrWhiteSpace(command.Subject))
            {
                await EnqueueRejectedAsync(command, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                await work.CommitAsync(cancellationToken);
                return Result.Ok();
            }

            await EnrollAsync(command, cancellationToken);
            await work.CommitAsync(cancellationToken);
            return Result.Ok();
        }

        private async Task EnrollAsync(EnrollStudentCommand command, CancellationToken cancellationToken)
        {
            Enrollment? existing = await enrollments.FindBySubjectAsync(command.Subject, cancellationToken);
            if (existing is not null)
            {
                await EnqueueConfirmedAsync(command, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return;
            }

            Result<Enrollment> created = Enrollment.Create(command.Subject, clock);
            if (!created.IsSuccess)
            {
                await EnqueueRejectedAsync(command, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return;
            }

            try
            {
                await enrollments.AddAsync(created.Value, cancellationToken);
                await EnqueueConfirmedAsync(command, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueSubjectException)
            {
                await EnqueueConfirmedAsync(command, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        private Task EnqueueConfirmedAsync(EnrollStudentCommand command, CancellationToken cancellationToken)
        {
            var payload = new EnrollmentConfirmedV1(command.RegistrationId, command.Subject, clock.GetUtcNow());
            return EnqueueAsync(
                command,
                payload,
                EventName.For<EnrollmentConfirmedV1>(),
                EventName.SchemaVersion<EnrollmentConfirmedV1>(),
                cancellationToken);
        }

        private Task EnqueueRejectedAsync(EnrollStudentCommand command, CancellationToken cancellationToken)
        {
            var payload = new EnrollmentRejectedV1(command.RegistrationId, command.Subject, clock.GetUtcNow());
            return EnqueueAsync(
                command,
                payload,
                EventName.For<EnrollmentRejectedV1>(),
                EventName.SchemaVersion<EnrollmentRejectedV1>(),
                cancellationToken);
        }

        private Task EnqueueAsync(
            EnrollStudentCommand command,
            object payload,
            string type,
            int schemaVersion,
            CancellationToken cancellationToken)
        {
            return outbox.EnqueueAsync(
                new OutboxMessage(
                    Guid.CreateVersion7(),
                    KafkaTopics.Enrollment,
                    command.RegistrationId.ToString("D"),
                    type,
                    schemaVersion,
                    payload,
                    command.CorrelationId,
                    null,
                    clock.GetUtcNow()),
                cancellationToken);
        }
    }
}
