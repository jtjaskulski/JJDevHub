using Identity.Application.Ports;
using Identity.Application.Tests.Memory;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Identity.Application.Tests
{
    public sealed class RegistrationHandlerTests
    {
        private const string Password = "s3cret-phrase";

        private static readonly DateTimeOffset At = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Confirmed_message_activates_account()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            (RegistrationSaga saga, Account account) = harness.WaitingStudent();

            Result completed = await harness.Complete.HandleAsync(
                new CompleteRegistrationCommand(Guid.CreateVersion7(), saga.Id, true),
                cancellationToken);

            completed.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.Completed);
            account.IsActive.ShouldBeTrue();
        }

        [Fact]
        public async Task Rejected_message_leaves_account_inactive_and_invite_consumed()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            Invite invite = harness.SeedInvite();
            Result<Guid> registered = await harness.Register.HandleAsync(
                new RegisterStudentCommand("student@example.com", Password, invite.Code, null),
                cancellationToken);
            registered.IsSuccess.ShouldBeTrue();
            RegistrationSaga saga = harness.Registrations.Committed[0];

            Result rejected = await harness.Complete.HandleAsync(
                new CompleteRegistrationCommand(Guid.CreateVersion7(), saga.Id, false),
                cancellationToken);

            rejected.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.Rejected);
            harness.Accounts.Committed[0].IsActive.ShouldBeFalse();
            invite.ConsumedAt.ShouldNotBeNull();
        }

        [Fact]
        public async Task Confirmation_after_timeout_does_not_activate()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            (RegistrationSaga saga, Account account) = harness.WaitingStudent();
            harness.Clock.Advance(TimeSpan.FromSeconds(61));
            saga.TimeOut(harness.Clock).IsSuccess.ShouldBeTrue();
            saga.Compensate(account).IsSuccess.ShouldBeTrue();

            Result confirmed = await harness.Complete.HandleAsync(
                new CompleteRegistrationCommand(Guid.CreateVersion7(), saga.Id, true),
                cancellationToken);

            confirmed.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.Compensated);
            account.IsActive.ShouldBeFalse();
        }

        [Fact]
        public async Task Expired_invite_does_not_create_account()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            var issuedAt = new FakeTimeProvider(At.AddDays(-8));
            Result<Invite> issued = Invite.Issue(Code(), issuedAt);
            issued.IsSuccess.ShouldBeTrue();
            harness.Invites.Seed(issued.Value);

            Result<Guid> registered = await harness.Register.HandleAsync(
                new RegisterStudentCommand("student@example.com", Password, issued.Value.Code, null),
                cancellationToken);

            registered.IsSuccess.ShouldBeFalse();
            registered.Error.Code.ShouldBe("identity.invite.expired");
            harness.Accounts.Committed.Count.ShouldBe(0);
            issued.Value.ConsumedAt.ShouldBeNull();
        }

        [Fact]
        public async Task Consumed_invite_does_not_create_account()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            Invite invite = harness.SeedInvite();
            invite.Consume(harness.Clock).IsSuccess.ShouldBeTrue();

            Result<Guid> registered = await harness.Register.HandleAsync(
                new RegisterStudentCommand("student@example.com", Password, invite.Code, null),
                cancellationToken);

            registered.IsSuccess.ShouldBeFalse();
            registered.Error.Code.ShouldBe("identity.invite.consumed");
            harness.Accounts.Committed.Count.ShouldBe(0);
        }

        [Fact]
        public async Task Registration_message_does_not_contain_password()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();
            Invite invite = harness.SeedInvite();

            Result<Guid> registered = await harness.Register.HandleAsync(
                new RegisterStudentCommand("student@example.com", Password, invite.Code, null),
                cancellationToken);

            registered.IsSuccess.ShouldBeTrue();
            registered.Value.Version.ShouldBe(7);
            harness.Outbox.Messages.Count.ShouldBe(1);
            OutboxMessage message = harness.Outbox.Messages[0];
            message.Type.ShouldBe("identity.registration-requested.v1");
            message.Topic.ShouldBe("identity.registration");
            message.Key.ShouldBe(registered.Value.ToString("D"));
            string payload = System.Text.Json.JsonSerializer.Serialize(message.Payload);
            payload.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
            payload.Contains("password", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            string log = string.Join('\n', harness.Logger.Lines);
            log.Contains(Password, StringComparison.Ordinal).ShouldBeFalse();
        }

        private static string Code()
        {
            return System.Buffers.Text.Base64Url.EncodeToString(new byte[32]);
        }

        private sealed class Harness
        {
            private Harness(
                RegisterStudentHandler register,
                CompleteRegistrationHandler complete,
                ScriptedAccounts accounts,
                ScriptedInvites invites,
                ScriptedRegistrations registrations,
                ScriptedOutbox outbox,
                FakeTimeProvider clock,
                ListLogger<RegisterStudentHandler> logger)
            {
                Register = register;
                Complete = complete;
                Accounts = accounts;
                Invites = invites;
                Registrations = registrations;
                Outbox = outbox;
                Clock = clock;
                Logger = logger;
            }

            public RegisterStudentHandler Register { get; }

            public CompleteRegistrationHandler Complete { get; }

            public ScriptedAccounts Accounts { get; }

            public ScriptedInvites Invites { get; }

            public ScriptedRegistrations Registrations { get; }

            public ScriptedOutbox Outbox { get; }

            public FakeTimeProvider Clock { get; }

            public ListLogger<RegisterStudentHandler> Logger { get; }

            public static Harness Create()
            {
                var accounts = new ScriptedAccounts();
                var invites = new ScriptedInvites();
                var registrations = new ScriptedRegistrations();
                var outbox = new ScriptedOutbox();
                var inbox = new ScriptedInbox();
                var unitOfWork = new ScriptedUnitOfWork(accounts, invites);
                unitOfWork.Watch(registrations.Save);
                var clock = new FakeTimeProvider(At);
                var logger = new ListLogger<RegisterStudentHandler>();
                var completeLogger = new ListLogger<CompleteRegistrationHandler>();
                var hasher = new PasswordHasher<Account>();
                var register = new RegisterStudentHandler(
                    invites,
                    accounts,
                    registrations,
                    outbox,
                    unitOfWork,
                    hasher,
                    clock,
                    logger);
                var complete = new CompleteRegistrationHandler(
                    registrations,
                    accounts,
                    inbox,
                    unitOfWork,
                    new ScriptedWorkScope(unitOfWork),
                    completeLogger);
                return new Harness(register, complete, accounts, invites, registrations, outbox, clock, logger);
            }

            public Invite SeedInvite()
            {
                Result<Invite> issued = Invite.Issue(Code(), Clock);
                issued.IsSuccess.ShouldBeTrue();
                Invites.Seed(issued.Value);
                return issued.Value;
            }

            public (RegistrationSaga Saga, Account Account) WaitingStudent()
            {
                Result<Account> created = Account.CreateInactive("student@example.com", "hash-value", Clock);
                created.IsSuccess.ShouldBeTrue();
                Accounts.CommitExisting(created.Value);
                RegistrationSaga saga = RegistrationSaga.Start(created.Value.Id);
                saga.Request(Clock).IsSuccess.ShouldBeTrue();
                Registrations.Seed(saga);
                return (saga, created.Value);
            }
        }
    }
}
