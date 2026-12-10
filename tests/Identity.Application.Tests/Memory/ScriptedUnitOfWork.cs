using Identity.Application.Ports;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedUnitOfWork(ScriptedAccounts accounts, ScriptedInvites invites) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            accounts.Save();
            invites.Save();
            return Task.CompletedTask;
        }
    }
}