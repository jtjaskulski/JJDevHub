using Contact.Application.Ports;

namespace Contact.Infrastructure.Memory
{
    public sealed class MemoryUnitOfWork : IUnitOfWork
    {
        public int Saves { get; private set; }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Saves++;
            return Task.CompletedTask;
        }
    }
}