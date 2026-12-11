using Identity.Application.Ports;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedUnitOfWork : IUnitOfWork
    {
        private readonly List<Action> _saves = [];

        public ScriptedUnitOfWork(ScriptedAccounts accounts, ScriptedInvites invites)
        {
            _saves.Add(accounts.Save);
            _saves.Add(invites.Save);
        }

        public void Watch(Action save)
        {
            _saves.Add(save);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (Action save in _saves)
            {
                save();
            }

            return Task.CompletedTask;
        }
    }
}
