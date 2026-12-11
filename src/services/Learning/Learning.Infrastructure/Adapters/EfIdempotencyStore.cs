using System.Security.Cryptography;
using System.Text;

using Learning.Application;
using Learning.Application.Ports;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Learning.Infrastructure.Adapters
{
    public sealed class EfIdempotencyStore(LearningDbContext context, TimeProvider clock) : IIdempotencyStore
    {
        public async Task<IIdempotencyLock> AcquireAsync(string scope, string key, CancellationToken cancellationToken)
        {
            IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                DateTimeOffset cutoff = clock.GetUtcNow().AddHours(-24);
                await context.IdempotencyKeys
                    .Where(row => row.CreatedAt < cutoff)
                    .ExecuteDeleteAsync(cancellationToken);
                long lockId = LockId(scope, key);
                await context.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({lockId})", cancellationToken);
                IdempotencyKey? row = await context.IdempotencyKeys.SingleOrDefaultAsync(
                    item => item.Scope == scope && item.Key == key,
                    cancellationToken);
                return new EfIdempotencyLock(context, transaction, clock, scope, key, ToEntry(row));
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                await transaction.DisposeAsync();
                throw;
            }
        }

        private static IdempotencyEntry? ToEntry(IdempotencyKey? row)
        {
            if (row is null)
            {
                return null;
            }

            return new IdempotencyEntry(row.StatusCode, row.ResponseBody, row.ContentType, row.Location, row.RequestHash);
        }

        private static long LockId(string scope, string key)
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(scope + "\n" + key));
            return BitConverter.ToInt64(hash, 0);
        }

        private sealed class EfIdempotencyLock : IIdempotencyLock
        {
            private readonly LearningDbContext _context;
            private readonly IDbContextTransaction _transaction;
            private readonly TimeProvider _clock;
            private readonly string _scope;
            private readonly string _key;
            private bool _completed;

            public EfIdempotencyLock(
                LearningDbContext context,
                IDbContextTransaction transaction,
                TimeProvider clock,
                string scope,
                string key,
                IdempotencyEntry? existing)
            {
                _context = context;
                _transaction = transaction;
                _clock = clock;
                _scope = scope;
                _key = key;
                Existing = existing;
            }

            public IdempotencyEntry? Existing { get; }

            public async Task SaveAsync(IdempotencyEntry entry, CancellationToken cancellationToken)
            {
                var row = new IdempotencyKey(
                    Guid.CreateVersion7(),
                    _scope,
                    _key,
                    entry.RequestHash,
                    entry.StatusCode,
                    entry.Body,
                    entry.ContentType,
                    entry.Location,
                    _clock.GetUtcNow());
                _context.IdempotencyKeys.Add(row);
                await _context.SaveChangesAsync(cancellationToken);
                await _transaction.CommitAsync(cancellationToken);
                _completed = true;
            }

            public async Task CompleteAsync(CancellationToken cancellationToken)
            {
                await _transaction.CommitAsync(cancellationToken);
                _completed = true;
            }

            public async ValueTask DisposeAsync()
            {
                if (!_completed)
                {
                    await _transaction.RollbackAsync();
                    _completed = true;
                }

                await _transaction.DisposeAsync();
            }
        }
    }
}