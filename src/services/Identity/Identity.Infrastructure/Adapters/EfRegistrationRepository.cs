using Identity.Application.Ports;
using Identity.Domain;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Adapters
{
    public sealed class EfRegistrationRepository(IdentityDbContext context) : IRegistrationRepository
    {
        public Task AddAsync(RegistrationSaga saga, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.RegistrationSagas.Add(saga);
            return Task.CompletedTask;
        }

        public Task<RegistrationSaga?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            return context.RegistrationSagas.FirstOrDefaultAsync(saga => saga.Id == id, cancellationToken);
        }

        public async Task<IReadOnlyList<RegistrationSaga>> ListWaitingBeforeAsync(
            DateTimeOffset cutoff,
            CancellationToken cancellationToken)
        {
            List<RegistrationSaga> rows = await context.RegistrationSagas
                .Where(saga => saga.State == RegistrationState.WaitingForLearning && saga.RequestedAt <= cutoff)
                .ToListAsync(cancellationToken);
            return rows;
        }

        public async Task<IReadOnlyList<RegistrationSaga>> ListByStateAsync(
            RegistrationState state,
            CancellationToken cancellationToken)
        {
            List<RegistrationSaga> rows = await context.RegistrationSagas
                .Where(saga => saga.State == state)
                .ToListAsync(cancellationToken);
            return rows;
        }
    }
}
