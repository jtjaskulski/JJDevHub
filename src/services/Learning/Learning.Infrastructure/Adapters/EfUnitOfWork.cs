using Learning.Application;
using Learning.Application.Ports;
using Learning.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

using Npgsql;

namespace Learning.Infrastructure.Adapters
{
    public sealed class EfUnitOfWork(LearningDbContext context) : IUnitOfWork
    {
        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            AdvanceVersions();
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConcurrencyConflictException();
            }
            catch (DbUpdateException exception) when (IsUniqueSlug(exception))
            {
                throw new UniqueSlugException();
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