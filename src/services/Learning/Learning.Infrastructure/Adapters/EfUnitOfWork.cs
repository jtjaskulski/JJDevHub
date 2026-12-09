using Learning.Application;
using Learning.Application.Ports;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;

using Npgsql;

namespace Learning.Infrastructure.Adapters
{
    public sealed class EfUnitOfWork(LearningDbContext context) : IUnitOfWork
    {
        private const string Savepoint = "write";

        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            AdvanceVersions();
            IDbContextTransaction? transaction = context.Database.CurrentTransaction;
            if (transaction is not null)
            {
                await transaction.CreateSavepointAsync(Savepoint, cancellationToken);
            }

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                await RecoverAsync(transaction, DetachModified, cancellationToken);
                throw new ConcurrencyConflictException();
            }
            catch (DbUpdateException exception) when (IsUniqueSlug(exception))
            {
                await RecoverAsync(transaction, DetachAdded, cancellationToken);
                throw new UniqueSlugException();
            }
        }

        private async Task RecoverAsync(
            IDbContextTransaction? transaction,
            Action recover,
            CancellationToken cancellationToken)
        {
            if (transaction is null)
            {
                return;
            }

            await transaction.RollbackToSavepointAsync(Savepoint, cancellationToken);
            recover();
        }

        private void DetachAdded()
        {
            Detach(EntityState.Added);
        }

        private void DetachModified()
        {
            Detach(EntityState.Modified);
        }

        private void Detach(EntityState state)
        {
            var matched = new List<EntityEntry>();
            foreach (EntityEntry entry in context.ChangeTracker.Entries())
            {
                if (entry.State == state)
                {
                    matched.Add(entry);
                }
            }

            foreach (EntityEntry entry in matched)
            {
                entry.State = EntityState.Detached;
            }
        }

        private void AdvanceVersions()
        {
            context.ChangeTracker.DetectChanges();
            foreach (EntityEntry entry in context.ChangeTracker.Entries())
            {
                AdvanceVersion(entry);
            }
        }

        private static bool IsUniqueSlug(Exception exception)
        {
            Exception? current = exception;
            while (current is not null)
            {
                if (current is PostgresException postgres && IsSlugConstraint(postgres))
                {
                    return true;
                }

                current = current.InnerException;
            }

            return false;
        }

        private static bool IsSlugConstraint(PostgresException postgres)
        {
            if (postgres.SqlState != PostgresErrorCodes.UniqueViolation)
            {
                return false;
            }

            if (postgres.ConstraintName is null)
            {
                return false;
            }

            return postgres.ConstraintName.StartsWith("ak_", StringComparison.Ordinal)
                && postgres.ConstraintName.EndsWith("_slug", StringComparison.Ordinal);
        }

        private static void AdvanceVersion(EntityEntry entry)
        {
            if (entry.State != EntityState.Modified)
            {
                return;
            }

            if (entry.Metadata.FindProperty("Version") is null)
            {
                return;
            }

            PropertyEntry version = entry.Property("Version");
            if (version.CurrentValue is not int current)
            {
                return;
            }

            version.CurrentValue = current + 1;
        }
    }
}