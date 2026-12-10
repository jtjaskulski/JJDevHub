using Identity.Domain;

namespace Identity.Application.Ports
{
    public interface IRegistrationRepository
    {
        Task AddAsync(RegistrationSaga saga, CancellationToken cancellationToken);

        Task<RegistrationSaga?> FindAsync(Guid id, CancellationToken cancellationToken);

        Task<IReadOnlyList<RegistrationSaga>> ListWaitingBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);

        Task<IReadOnlyList<RegistrationSaga>> ListByStateAsync(RegistrationState state, CancellationToken cancellationToken);
    }
}
