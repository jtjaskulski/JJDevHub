using Identity.Application.Tests.Memory;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;

using Shouldly;

namespace Identity.Application.Tests
{
    public sealed class AuthenticateAccountHandlerTests
    {
        private const string Password = "not-a-real-password";

        [Fact]
        public async Task Unknown_email_and_wrong_password_share_one_code()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var accounts = new ScriptedAccounts();
            var handler = new AuthenticateAccountHandler(accounts, new PasswordHasher<Account>());
            accounts.CommitExisting(AccountOf("student@example.com", Password));

            Result<Account> unknown = await handler.HandleAsync(
                new AuthenticateAccountCommand("missing@example.com", Password),
                cancellationToken);
            Result<Account> wrong = await handler.HandleAsync(
                new AuthenticateAccountCommand("student@example.com", "other-password"),
                cancellationToken);

            unknown.IsSuccess.ShouldBeFalse();
            wrong.IsSuccess.ShouldBeFalse();
            unknown.Error.Code.ShouldBe(AuthenticateAccountHandler.InvalidCredentials);
            wrong.Error.Code.ShouldBe(unknown.Error.Code);
        }

        [Fact]
        public async Task Matching_password_returns_the_account()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var accounts = new ScriptedAccounts();
            var handler = new AuthenticateAccountHandler(accounts, new PasswordHasher<Account>());
            Account account = AccountOf("student@example.com", Password);
            accounts.CommitExisting(account);

            Result<Account> authenticated = await handler.HandleAsync(
                new AuthenticateAccountCommand("student@example.com", Password),
                cancellationToken);

            authenticated.IsSuccess.ShouldBeTrue();
            authenticated.Value.Id.ShouldBe(account.Id);
            authenticated.Value.Role.ShouldBe(Account.Student);
        }

        [Fact]
        public async Task Inactive_account_with_matching_password_is_inactive()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var accounts = new ScriptedAccounts();
            var handler = new AuthenticateAccountHandler(accounts, new PasswordHasher<Account>());
            accounts.CommitExisting(Inactive(Password));

            Result<Account> authenticated = await handler.HandleAsync(
                new AuthenticateAccountCommand("student@example.com", Password),
                cancellationToken);

            authenticated.IsSuccess.ShouldBeFalse();
            authenticated.Error.Kind.ShouldBe(ResultErrorKind.Forbidden);
            authenticated.Error.Code.ShouldBe("identity.account.inactive");
        }

        [Fact]
        public async Task Inactive_account_with_wrong_password_stays_invalid_credentials()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var accounts = new ScriptedAccounts();
            var handler = new AuthenticateAccountHandler(accounts, new PasswordHasher<Account>());
            accounts.CommitExisting(Inactive(Password));

            Result<Account> authenticated = await handler.HandleAsync(
                new AuthenticateAccountCommand("student@example.com", "other-password"),
                cancellationToken);

            authenticated.IsSuccess.ShouldBeFalse();
            authenticated.Error.Code.ShouldBe(AuthenticateAccountHandler.InvalidCredentials);
        }

        private static Account Inactive(string password)
        {
            var hasher = new PasswordHasher<Account>();
            Result<Account> shell = Account.Create("student@example.com", "pending", Account.Student, TimeProvider.System);
            shell.IsSuccess.ShouldBeTrue();
            string hash = hasher.HashPassword(shell.Value, password);
            Result<Account> created = Account.CreateInactive("student@example.com", hash, TimeProvider.System);
            created.IsSuccess.ShouldBeTrue();
            return created.Value;
        }

        private static Account AccountOf(string email, string password)
        {
            var hasher = new PasswordHasher<Account>();
            Result<Account> shell = Account.Create(email, "pending", Account.Student, TimeProvider.System);
            shell.IsSuccess.ShouldBeTrue();
            string hash = hasher.HashPassword(shell.Value, password);
            Result<Account> created = Account.Create(email, hash, Account.Student, TimeProvider.System);
            created.IsSuccess.ShouldBeTrue();
            return created.Value;
        }
    }
}