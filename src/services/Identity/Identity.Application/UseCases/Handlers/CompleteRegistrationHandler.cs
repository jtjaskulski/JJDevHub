using Identity.Application.Ports;
using Identity.Application.UseCases.Commands;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Logging;

namespace Identity.Application.UseCases.Handlers
{
    public sealed class CompleteRegistrationHandler(
        IRegistrationRepository registrations,
        IAccountRepository accounts,
        IInbox inbox,
        IUnitOfWork unitOfWork,
        IWorkScope workScope,
        ILogger<CompleteRegistrationHandler> logger)
    {
        public const string ConsumerName = "identity-registration";

        public async Task<Result> HandleAsync(CompleteRegistrationCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            await using IWork work = await workScope.BeginAsync(cancellationToken);
            bool fresh = await inbox.TryRegisterAsync(ConsumerName, command.MessageId, cancellationToken);
            if (!fresh)
            {
                await work.CommitAsync(cancellationToken);
                return Result.Ok();
            }

            RegistrationSaga? saga = await registrations.FindAsync(command.RegistrationId, cancellationToken);
            if (saga is null)
            {
                await work.CommitAsync(cancellationToken);
                return Result.Fail(ResultErrorKind.NotFound, "identity.registration.missing");
            }

            Account? account = await accounts.FindByIdAsync(saga.AccountId, cancellationToken);
            if (account is null)
            {
                await work.CommitAsync(cancellationToken);
                return Result.Fail(ResultErrorKind.NotFound, "identity.account.missing");
            }

            Result applied = command.Accepted ? saga.Confirm(account) : saga.Reject(account);
            if (!applied.IsSuccess)
            {
                await work.CommitAsync(cancellationToken);
                return applied;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await work.CommitAsync(cancellationToken);
            logger.LogInformation("Rejestracja {RegistrationId} jest {State}.", saga.Id, saga.State);
            return Result.Ok();
        }
    }
}
