using Identity.Application.Ports;
using Identity.Application.UseCases.Commands;
using Identity.Domain;

using JJDevHub.Audit;
using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Identity.Application.UseCases.Handlers
{
    public sealed class SeedOwnerHandler(
        IAccountRepository accounts,
        IUnitOfWork unitOfWork,
        PasswordHasher<Account> hasher,
        TimeProvider clock,
        ILogger<SeedOwnerHandler> logger,
        IAuditLog audit)
    {
        private const string SubjectHash = "subject";

        public async Task<Result> HandleAsync(SeedOwnerCommand command, CancellationToken cancellationToken)
        {
            string email = Account.NormalizeEmail(command.Email);
            if (email.Length == 0)
            {
                return Result.Fail(ResultErrorKind.Invalid, "identity.email.blank");
            }

            if (string.IsNullOrWhiteSpace(command.Password))
            {
                return Result.Fail(ResultErrorKind.Invalid, "identity.password.blank");
            }

            Account? owner = await accounts.FindOwnerAsync(cancellationToken);
            if (owner is not null)
            {
                LogExisting(owner);
                return Result.Ok();
            }

            Account? taken = await accounts.FindByEmailAsync(email, cancellationToken);
            if (taken is not null)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.email.taken");
            }

            Result<string> hash = Hash(email, command.Password);
            if (!hash.IsSuccess)
            {
                return Result.Fail(hash.Error);
            }

            Result<Account> created = Account.Create(email, hash.Value, Account.Owner, clock);
            if (!created.IsSuccess)
            {
                return Result.Fail(created.Error);
            }

            Account account = created.Value;
            await accounts.AddAsync(account, cancellationToken);
            await audit.AppendAsync(
                new AuditDraft(
                    clock.GetUtcNow(),
                    AuditActors.Seed,
                    AuditDocuments.AccountCreatedAction,
                    AuditDocuments.AccountType,
                    account.Id,
                    null,
                    AuditDocuments.AccountCreated(account.Email, account.Role),
                    Guid.CreateVersion7().ToString("N")),
                cancellationToken);
            try
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueEmailException)
            {
                return await AfterEmailConflictAsync(email, cancellationToken);
            }
            catch (UniqueOwnerException)
            {
                return await AfterOwnerConflictAsync(cancellationToken);
            }

            LogCreated(account);
            return Result.Ok();
        }

        private Result<string> Hash(string email, string password)
        {
            Result<Account> subject = Account.Create(email, SubjectHash, Account.Owner, clock);
            if (!subject.IsSuccess)
            {
                return Result<string>.Fail(subject.Error);
            }

            return Result<string>.Ok(hasher.HashPassword(subject.Value, password));
        }

        private async Task<Result> AfterEmailConflictAsync(string email, CancellationToken cancellationToken)
        {
            Account? existing = await accounts.FindByEmailAsync(email, cancellationToken);
            if (existing is not null && existing.Role == Account.Owner && existing.Email == email)
            {
                LogExisting(existing);
                return Result.Ok();
            }

            return Result.Fail(ResultErrorKind.Conflict, "identity.email.taken");
        }

        private async Task<Result> AfterOwnerConflictAsync(CancellationToken cancellationToken)
        {
            Account? owner = await accounts.FindOwnerAsync(cancellationToken);
            if (owner is not null)
            {
                LogExisting(owner);
                return Result.Ok();
            }

            return Result.Fail(ResultErrorKind.Conflict, "identity.email.taken");
        }

        private void LogExisting(Account account)
        {
            logger.LogInformation("Konto właściciela jest. {AccountId}", account.Id);
        }

        private void LogCreated(Account account)
        {
            logger.LogInformation("Konto właściciela zapisane. {AccountId}", account.Id);
        }
    }
}