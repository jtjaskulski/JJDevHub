using Contact.Application.Ports;
using Contact.Application.UseCases.Commands;
using Contact.Domain;

using JJDevHub.Shared.Kernel;

namespace Contact.Application.UseCases.Handlers
{
    public sealed class ReceiveStudentInquiryHandler(
        ICurrentActor actor,
        IStudentInquiryRepository inquiries,
        IOutbox outbox,
        IUnitOfWork unitOfWork,
        ICorrelationId correlation,
        TimeProvider clock)
    {
        public async Task<Result<Guid>> HandleAsync(ReceiveStudentInquiryCommand command, CancellationToken cancellationToken)
        {
            if (!actor.IsStudent || string.IsNullOrWhiteSpace(actor.Name))
            {
                return Result<Guid>.Fail(ResultErrorKind.Forbidden, InquiryRules.StudentForbidden);
            }

            if (string.IsNullOrWhiteSpace(actor.Email))
            {
                return Result<Guid>.Fail(ResultErrorKind.Invalid, InquiryRules.EmailMissing);
            }

            Result<StudentInquiry> created = StudentInquiry.Receive(
                actor.Name,
                actor.Email,
                command.Topic,
                command.Message,
                clock);
            if (!created.IsSuccess)
            {
                return Result<Guid>.Fail(created.Error);
            }

            await inquiries.AddAsync(created.Value, cancellationToken);
            await outbox.EnqueueAsync(InquiryFacts.Student(created.Value, correlation.Current), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Ok(created.Value.Id);
        }
    }
}