using Identity.Application.Ports;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

namespace Identity.Infrastructure
{
    public sealed class RegistrationTimeout(
        IRegistrationRepository registrations,
        IAccountRepository accounts,
        IUnitOfWork unitOfWork,
        TimeProvider clock)
    {
        public static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

        public static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

        public async Task<int> SweepAsync(CancellationToken cancellationToken)
        {
            int timedOut = await MarkTimedOutAsync(cancellationToken);
            int compensated = await CompensateAsync(cancellationToken);
            return timedOut + compensated;
        }

        private async Task<int> MarkTimedOutAsync(CancellationToken cancellationToken)
        {
            DateTimeOffset cutoff = clock.GetUtcNow() - Limit;
            IReadOnlyList<RegistrationSaga> due = await registrations.ListWaitingBeforeAsync(cutoff, cancellationToken);
            int changed = 0;
            foreach (RegistrationSaga saga in due)
            {
                Result timedOut = saga.TimeOut(clock);
                if (!timedOut.IsSuccess)
                {
                    continue;
                }

                changed++;
            }

            if (changed == 0)
            {
                return 0;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return changed;
        }

        private async Task<int> CompensateAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<RegistrationSaga> timedOut = await registrations.ListByStateAsync(
                RegistrationState.TimedOut,
                cancellationToken);
            int changed = 0;
            foreach (RegistrationSaga saga in timedOut)
            {
                Account? account = await accounts.FindByIdAsync(saga.AccountId, cancellationToken);
                if (account is null)
                {
                    continue;
                }

                Result compensated = saga.Compensate(account);
                if (!compensated.IsSuccess)
                {
                    continue;
                }

                changed++;
            }

            if (changed == 0)
            {
                return 0;
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return changed;
        }
    }
}
