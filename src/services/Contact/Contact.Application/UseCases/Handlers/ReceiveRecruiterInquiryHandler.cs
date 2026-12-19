using Contact.Application.Ports;
using Contact.Application.UseCases.Commands;
using Contact.Domain;

using JJDevHub.Shared.Kernel;

namespace Contact.Application.UseCases.Handlers
{
    public sealed class ReceiveRecruiterInquiryHandler(
        IRecruiterInquiryRepository inquiries,
        IOutbox outbox,
        IUnitOfWork unitOfWork,
        ICorrelationId correlation,
        TimeProvider clock)
    {
        public async Task<Result<Guid>> HandleAsync(ReceiveRecruiterInquiryCommand command, CancellationToken cancellationToken)
        {
            Result<RecruiterInquiry> created = RecruiterInquiry.Receive(
                command.Name,
                command.Email,
                command.Message,
                clock);
            if (!created.IsSuccess)
            {
                return Result<Guid>.Fail(created.Error);
            }

            await inquiries.AddAsync(created.Value, cancellationToken);
            await outbox.EnqueueAsync(InquiryFacts.Recruiter(created.Value, correlation.Current), cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<Guid>.Ok(created.Value.Id);
        }
    }
}