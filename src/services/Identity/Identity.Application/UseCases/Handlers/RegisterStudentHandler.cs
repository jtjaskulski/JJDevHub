using Identity.Application.Ports;
using Identity.Application.UseCases.Commands;
using Identity.Contracts;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Identity.Application.UseCases.Handlers
{
    public sealed class RegisterStudentHandler(
        IInviteRepository invites,
        IAccountRepository accounts,
        IRegistrationRepository registrations,
        IOutbox outbox,
        IUnitOfWork unitOfWork,
        PasswordHasher<Account> hasher,
        TimeProvider clock,
        ILogger<RegisterStudentHandler> logger)
    {
        private const string SubjectHash = "subject";

        public async Task<Result<Guid>> HandleAsync(RegisterStudentCommand command, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(command);
            string email = Account.NormalizeEmail(command.Email);
            if (email.Length == 0)
            {
                return Result<Guid>.Fail(ResultErrorKind.Invalid, "identity.email.blank");
            }

            if (string.IsNullOrWhiteSpace(command.Password))
            {
                return Result<Guid>.Fail(ResultErrorKind.Invalid, "identity.password.blank");
            }

            Invite? invite = await invites.FindByCodeAsync(command.Code, cancellationToken);
            if (invite is null)
            {
                return Result<Guid>.Fail(ResultErrorKind.Invalid, "identity.invite.unknown");
            }

            Account? taken = await accounts.FindByEmailAsync(email, cancellationToken);
            if (taken is not null)
            {
                return Result<Guid>.Fail(ResultErrorKind.Conflict, "identity.email.taken");
            }

            Result<string> hash = Hash(email, command.Password);
            if (!hash.IsSuccess)
            {
                return Result<Guid>.Fail(hash.Error);
            }

            Result<Account> created = Account.CreateInactive(email, hash.Value, clock);
            if (!created.IsSuccess)
            {
                return Result<Guid>.Fail(created.Error);
            }

            Result consumed = invite.Consume(clock);
            if (!consumed.IsSuccess)
            {
                return Result<Guid>.Fail(consumed.Error);
            }

            Account account = created.Value;
            RegistrationSaga saga = RegistrationSaga.Start(account.Id);
            Result requested = saga.Request(clock);
            if (!requested.IsSuccess)
            {
                return Result<Guid>.Fail(requested.Error);
            }

            await accounts.AddAsync(account, cancellationToken);
            await registrations.AddAsync(saga, cancellationToken);
            await EnqueueAsync(saga, account, command.CorrelationId, cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueEmailException)
            {
                return Result<Guid>.Fail(ResultErrorKind.Conflict, "identity.email.taken");
            }

            logger.LogInformation("Rejestracja przyjęta. {RegistrationId}", saga.Id);
            return Result<Guid>.Ok(saga.Id);
        }

        private Result<string> Hash(string email, string password)
        {
            Result<Account> subject = Account.Create(email, SubjectHash, Account.Student, clock);
            if (!subject.IsSuccess)
            {
                return Result<string>.Fail(subject.Error);
            }

            return Result<string>.Ok(hasher.HashPassword(subject.Value, password));
        }

        private Task EnqueueAsync(
            RegistrationSaga saga,
            Account account,
            string? correlationId,
            CancellationToken cancellationToken)
        {
            string? correlation = string.IsNullOrWhiteSpace(correlationId) ? null : correlationId;
            var payload = new RegistrationRequestedV1(saga.Id, account.Id.ToString("D"), clock.GetUtcNow());
            return outbox.EnqueueAsync(
                new OutboxMessage(
                    Guid.CreateVersion7(),
                    KafkaTopics.Registration,
                    saga.Id.ToString("D"),
                    EventName.For<RegistrationRequestedV1>(),
                    EventName.SchemaVersion<RegistrationRequestedV1>(),
                    payload,
                    correlation,
                    null,
                    clock.GetUtcNow()),
                cancellationToken);
        }
    }
}
