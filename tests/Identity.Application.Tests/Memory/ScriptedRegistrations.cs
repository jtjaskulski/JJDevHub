using Identity.Application.Ports;
using Identity.Domain;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedRegistrations : IRegistrationRepository
    {
        private readonly List<RegistrationSaga> _committed = [];

        private readonly List<RegistrationSaga> _pending = [];

        public IReadOnlyList<RegistrationSaga> Committed => _committed;

        public Task AddAsync(RegistrationSaga saga, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _pending.Add(saga);
            return Task.CompletedTask;
        }

        public Task<RegistrationSaga?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RegistrationSaga? found = null;
            foreach (RegistrationSaga saga in _committed)
            {
                if (saga.Id == id)
                {
                    found = saga;
                }
            }

            return Task.FromResult(found);
        }

        public Task<IReadOnlyList<RegistrationSaga>> ListWaitingBeforeAsync(
            DateTimeOffset cutoff,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var due = new List<RegistrationSaga>();
            foreach (RegistrationSaga saga in _committed)
            {
                if (saga.State == RegistrationState.WaitingForLearning && saga.RequestedAt <= cutoff)
                {
                    due.Add(saga);
                }
            }

            return Task.FromResult<IReadOnlyList<RegistrationSaga>>(due);
        }

        public Task<IReadOnlyList<RegistrationSaga>> ListByStateAsync(
            RegistrationState state,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var matched = new List<RegistrationSaga>();
            foreach (RegistrationSaga saga in _committed)
            {
                if (saga.State == state)
                {
                    matched.Add(saga);
                }
            }

            return Task.FromResult<IReadOnlyList<RegistrationSaga>>(matched);
        }

        public void Seed(RegistrationSaga saga)
        {
            _committed.Add(saga);
        }

        public void Save()
        {
            _committed.AddRange(_pending);
            _pending.Clear();
        }
    }
}
