using Learning.Application.Ports;

namespace Learning.Api.Tests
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