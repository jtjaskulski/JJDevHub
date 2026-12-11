using Identity.Application.Ports;
using Identity.Application.UseCases.Commands;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;

namespace Identity.Application.UseCases.Handlers
{
    public sealed class AuthenticateAccountHandler(IAccountRepository accounts, PasswordHasher<Account> hasher)
    {
        public const string InvalidCredentials = "identity.credentials.invalid";

        public async Task<Result<Account>> HandleAsync(
            AuthenticateAccountCommand command,
            CancellationToken cancellationToken)
        {
            string email = Account.NormalizeEmail(command.Email);
            if (email.Length == 0 || string.IsNullOrWhiteSpace(command.Password))
            {
                return Result<Account>.Fail(ResultErrorKind.Invalid, InvalidCredentials);
            }

            Account? account = await accounts.FindByEmailAsync(email, cancellationToken);
            if (account is null)
            {
                return Result<Account>.Fail(ResultErrorKind.Invalid, InvalidCredentials);
            }

            PasswordVerificationResult verification = hasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                command.Password);
            if (verification == PasswordVerificationResult.Failed)
            {
                return Result<Account>.Fail(ResultErrorKind.Invalid, InvalidCredentials);
            }

            if (!account.IsActive)
            {
                return Result<Account>.Fail(ResultErrorKind.Forbidden, "identity.account.inactive");
            }

            return Result<Account>.Ok(account);
        }
    }
}