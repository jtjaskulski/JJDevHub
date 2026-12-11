using JJDevHub.Shared.Kernel;

namespace Identity.Domain
{
    public sealed class RegistrationSaga : Entity
    {
        private static readonly TimeSpan Silence = TimeSpan.FromSeconds(60);

        private RegistrationSaga(Guid id, Guid accountId)
            : base(id)
        {
            AccountId = accountId;
            State = RegistrationState.Started;
            Version = 1;
        }

        private RegistrationSaga()
            : base(Guid.Empty)
        {
            State = RegistrationState.Started;
            Version = 1;
        }

        public Guid AccountId { get; }

        public DateTimeOffset RequestedAt { get; private set; }

        public RegistrationState State { get; private set; }

        public int Version { get; private set; }

        public static RegistrationSaga Start(Guid accountId)
        {
            return new RegistrationSaga(Guid.CreateVersion7(), accountId);
        }

        public Result Request(TimeProvider clock)
        {
            if (State != RegistrationState.Started)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.registration.state");
            }

            RequestedAt = clock.GetUtcNow();
            State = RegistrationState.WaitingForLearning;
            return Result.Ok();
        }

        public Result Confirm(Account account)
        {
            if (account.Id != AccountId)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.registration.account");
            }

            if (State != RegistrationState.WaitingForLearning)
            {
                return Result.Ok();
            }

            Result activated = account.Activate();
            if (!activated.IsSuccess)
            {
                return activated;
            }

            State = RegistrationState.Completed;
            return Result.Ok();
        }

        public Result Reject(Account account)
        {
            if (account.Id != AccountId)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.registration.account");
            }

            if (State != RegistrationState.WaitingForLearning)
            {
                return Result.Ok();
            }

            account.Deactivate();
            State = RegistrationState.Rejected;
            return Result.Ok();
        }

        public Result TimeOut(TimeProvider clock)
        {
            if (State != RegistrationState.WaitingForLearning)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.registration.state");
            }

            DateTimeOffset now = clock.GetUtcNow();
            if (now - RequestedAt < Silence)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.registration.notdue");
            }

            State = RegistrationState.TimedOut;
            return Result.Ok();
        }

        public Result Compensate(Account account)
        {
            if (account.Id != AccountId)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.registration.account");
            }

            if (State == RegistrationState.Compensated)
            {
                account.Deactivate();
                return Result.Ok();
            }

            if (State != RegistrationState.TimedOut)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.registration.state");
            }

            State = RegistrationState.Compensated;
            account.Deactivate();
            return Result.Ok();
        }

        public override string ToString()
        {
            return "RegistrationSaga " + Id + " " + State;
        }
    }
}
