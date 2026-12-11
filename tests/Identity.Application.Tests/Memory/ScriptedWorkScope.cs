using Identity.Application.Ports;

namespace Identity.Application.Tests.Memory
{
    internal sealed class ScriptedWorkScope(ScriptedUnitOfWork unitOfWork) : IWorkScope
    {
        public Task<IWork> BeginAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IWork>(new Work(unitOfWork));
        }

        private sealed class Work(ScriptedUnitOfWork unitOfWork) : IWork
        {
            public Task CommitAsync(CancellationToken cancellationToken)
            {
                return unitOfWork.SaveChangesAsync(cancellationToken);
            }

            public ValueTask DisposeAsync()
            {
                return ValueTask.CompletedTask;
            }
        }
    }
}
