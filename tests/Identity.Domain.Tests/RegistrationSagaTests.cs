using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Identity.Domain.Tests
{
    public sealed class RegistrationSagaTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Timeout_deactivates_account_when_learning_is_silent()
        {
            (RegistrationSaga saga, Account account, FakeTimeProvider clock) = Waiting();
            clock.Advance(TimeSpan.FromSeconds(61));

            Result timedOut = saga.TimeOut(clock);
            timedOut.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.TimedOut);

            Result compensated = saga.Compensate(account);

            compensated.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.Compensated);
            account.IsActive.ShouldBeFalse();
        }

        [Fact]
        public void Expire_before_60_seconds_keeps_waiting()
        {
            (RegistrationSaga saga, Account account, FakeTimeProvider clock) = Waiting();
            clock.Advance(TimeSpan.FromSeconds(59));

            Result timedOut = saga.TimeOut(clock);

            timedOut.IsSuccess.ShouldBeFalse();
            timedOut.Error.Code.ShouldBe("identity.registration.notdue");
            saga.State.ShouldBe(RegistrationState.WaitingForLearning);
            account.IsActive.ShouldBeFalse();
        }

        [Fact]
        public void Reject_leaves_account_inactive()
        {
            (RegistrationSaga saga, Account account, _) = Waiting();

            Result rejected = saga.Reject(account);

            rejected.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.Rejected);
            account.IsActive.ShouldBeFalse();
        }

        [Fact]
        public void Confirm_after_expire_does_not_activate()
        {
            (RegistrationSaga saga, Account account, FakeTimeProvider clock) = Waiting();
            clock.Advance(TimeSpan.FromSeconds(61));
            saga.TimeOut(clock).IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.TimedOut);
            saga.Compensate(account).IsSuccess.ShouldBeTrue();

            Result confirmed = saga.Confirm(account);

            confirmed.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.Compensated);
            account.IsActive.ShouldBeFalse();
        }

        [Fact]
        public void Create_inactive_student_is_not_active()
        {
            Result<Account> created = Account.CreateInactive("student@example.com", "hash-value", new FakeTimeProvider(At));

            created.IsSuccess.ShouldBeTrue();
            created.Value.Role.ShouldBe(Account.Student);
            created.Value.IsActive.ShouldBeFalse();
        }

        [Fact]
        public void Create_owner_stays_active()
        {
            Result<Account> created = Account.Create("owner@example.com", "hash-value", Account.Owner, new FakeTimeProvider(At));

            created.IsSuccess.ShouldBeTrue();
            created.Value.IsActive.ShouldBeTrue();
        }

        private static (RegistrationSaga Saga, Account Account, FakeTimeProvider Clock) Waiting()
        {
            var clock = new FakeTimeProvider(At);
            Result<Account> created = Account.CreateInactive("student@example.com", "hash-value", clock);
            created.IsSuccess.ShouldBeTrue();
            RegistrationSaga saga = RegistrationSaga.Start(created.Value.Id);
            saga.State.ShouldBe(RegistrationState.Started);
            Result requested = saga.Request(clock);
            requested.IsSuccess.ShouldBeTrue();
            saga.State.ShouldBe(RegistrationState.WaitingForLearning);
            created.Value.IsActive.ShouldBeFalse();
            return (saga, created.Value, clock);
        }
    }
}
