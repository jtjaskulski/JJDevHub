using Learning.Application.Ports;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore.Storage;

namespace Learning.Infrastructure.Adapters
{
    public sealed class EfWorkScope(LearningDbContext context) : IWorkScope
    {
        public async Task<IWork> BeginAsync(CancellationToken cancellationToken)
        {
            IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            return new Work(transaction);
        }

        private sealed class Work(IDbContextTransaction transaction) : IWork
        {
            private bool _finished;

            public async Task CommitAsync(CancellationToken cancellationToken)
            {
                await transaction.CommitAsync(cancellationToken);
                _finished = true;
            }

            public async ValueTask DisposeAsync()
            {
                if (!_finished)
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    _finished = true;
                }

                await transaction.DisposeAsync();
            }
        }
    }
}
