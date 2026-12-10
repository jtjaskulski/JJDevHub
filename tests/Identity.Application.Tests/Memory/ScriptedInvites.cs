using Identity.Application.Ports;
using Identity.Domain;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedInvites : IInviteRepository
    {
        private readonly List<Invite> _committed = [];

        private readonly List<Invite> _pending = [];

        public IReadOnlyList<Invite> Committed => _committed;

        public Task AddAsync(Invite invite, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _pending.Add(invite);
            return Task.CompletedTask;
        }

        public void Save()
        {
            _committed.AddRange(_pending);
            _pending.Clear();
        }
    }
}