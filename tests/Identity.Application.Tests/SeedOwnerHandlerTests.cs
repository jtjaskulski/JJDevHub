using System.Text.Json;

using Identity.Application.Tests.Memory;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using JJDevHub.Audit;
using JJDevHub.Shared.Kernel;
using JJDevHub.Testing;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Identity.Application.Tests
{
    public sealed class SeedOwnerHandlerTests
    {
        private const string Password = "not-a-real-password";

        [Fact]
        public async Task Seed_second_call_does_not_add()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            harness.Accounts.CommitExisting(AccountOf("owner@example.com", Account.Owner, harness.Clock));

            Result result = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("other@example.com", Password),
                cancellationToken);

            result.IsSuccess.ShouldBeTrue();
            harness.Accounts.AddCalls.ShouldBe(0);
            harness.Accounts.Committed.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Seed_email_of_student_returns_taken()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            harness.Accounts.CommitExisting(AccountOf("student@example.com", Account.Student, harness.Clock));

            Result result = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("student@example.com", Password),
                cancellationToken);

            result.IsSuccess.ShouldBeFalse();
            result.Error.Kind.ShouldBe(ResultErrorKind.Conflict);
            result.Error.Code.ShouldBe("identity.email.taken");
            harness.Accounts.AddCalls.ShouldBe(0);
        }

        [Fact]
        public async Task Seed_unique_email_of_same_owner_returns_ok()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            harness.Accounts.SaveFailure = new UniqueEmailException();
            harness.Accounts.OnSaveFailure = () =>
            {
                harness.Accounts.CommitExisting(AccountOf("owner@example.com", Account.Owner, harness.Clock));
            };

            Result result = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("owner@example.com", Password),
                cancellationToken);

            result.IsSuccess.ShouldBeTrue();
            harness.Accounts.Committed.Count.ShouldBe(1);
            harness.Accounts.Committed[0].PasswordHash.ShouldBe("existing-hash");
        }

        [Fact]
        public async Task Seed_unique_owner_returns_ok_without_second_row()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            harness.Accounts.SaveFailure = new UniqueOwnerException();
            harness.Accounts.OnSaveFailure = () =>
            {
                harness.Accounts.CommitExisting(AccountOf("first@example.com", Account.Owner, harness.Clock));
            };

            Result result = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("second@example.com", Password),
                cancellationToken);

            result.IsSuccess.ShouldBeTrue();
            harness.Accounts.Committed.Count.ShouldBe(1);
            harness.Accounts.Committed[0].Email.ShouldBe("first@example.com");
        }

        [Fact]
        public async Task Seed_stores_hash_that_verifies_and_log_omits_secret()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();

            Result result = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("owner@example.com", Password),
                cancellationToken);

            result.IsSuccess.ShouldBeTrue();
            Account stored = harness.Accounts.Committed[0];
            stored.PasswordHash.ShouldNotBe(Password);
            stored.PasswordHash.ShouldNotBe("subject");
            var hasher = new PasswordHasher<Account>();
            hasher.VerifyHashedPassword(stored, stored.PasswordHash, Password)
                .ShouldNotBe(PasswordVerificationResult.Failed);
            string log = string.Join('\n', harness.Logger.Lines);
            log.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
            log.Contains(stored.PasswordHash, StringComparison.Ordinal).ShouldBeFalse();
            log.Contains(stored.Email, StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        public async Task Seed_records_system_seed_without_password()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();

            Result first = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("owner@example.com", Password),
                cancellationToken);
            Result second = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("other@example.com", Password),
                cancellationToken);
            AuditDraft draft = harness.Audit.Drafts[0];
            string after = draft.After ?? throw new InvalidOperationException("identity.audit.missing");
            using JsonDocument document = JsonDocument.Parse(after);

            first.IsSuccess.ShouldBeTrue();
            second.IsSuccess.ShouldBeTrue();
            harness.Audit.Drafts.Count.ShouldBe(1);
            draft.Actor.ShouldBe(AuditActors.Seed);
            draft.Before.ShouldBeNull();
            after.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
            document.RootElement.EnumerateObject().Select(property => property.Name).ShouldBe(["email", "role"]);
        }

        [Fact]
        public void Command_text_omits_password()
        {
            var command = new SeedOwnerCommand("owner@example.com", Password);

            command.ToString().Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
        }

        [Fact]
        public async Task Seed_blank_password_does_not_add()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();

            Result result = await harness.Handler.HandleAsync(
                new SeedOwnerCommand("owner@example.com", "  "),
                cancellationToken);

            result.IsSuccess.ShouldBeFalse();
            result.Error.Code.ShouldBe("identity.password.blank");
            harness.Accounts.AddCalls.ShouldBe(0);
        }

        private static Account AccountOf(string email, string role, TimeProvider clock)
        {
            Result<Account> created = Account.Create(email, "existing-hash", role, clock);
            created.IsSuccess.ShouldBeTrue();
            return created.Value;
        }

        private sealed class Harness
        {
            private Harness(
                SeedOwnerHandler handler,
                ScriptedAccounts accounts,
                ListLogger<SeedOwnerHandler> logger,
                FakeTimeProvider clock,
                RecordingAudit audit)
            {
                Handler = handler;
                Accounts = accounts;
                Logger = logger;
                Clock = clock;
                Audit = audit;
            }

            public SeedOwnerHandler Handler { get; }

            public ScriptedAccounts Accounts { get; }

            public ListLogger<SeedOwnerHandler> Logger { get; }

            public FakeTimeProvider Clock { get; }

            public RecordingAudit Audit { get; }

            public static Harness Create()
            {
                var accounts = new ScriptedAccounts();
                var invites = new ScriptedInvites();
                var unitOfWork = new ScriptedUnitOfWork(accounts, invites);
                var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero));
                var logger = new ListLogger<SeedOwnerHandler>();
                var audit = new RecordingAudit();
                var handler = new SeedOwnerHandler(accounts, unitOfWork, new PasswordHasher<Account>(), clock, logger, audit);
                return new Harness(handler, accounts, logger, clock, audit);
            }
        }
    }
}