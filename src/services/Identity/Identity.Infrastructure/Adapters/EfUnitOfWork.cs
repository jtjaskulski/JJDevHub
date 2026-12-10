using Identity.Application;
using Identity.Application.Ports;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

using Npgsql;

namespace Identity.Infrastructure.Adapters
{
    public sealed class EfUnitOfWork(IdentityDbContext context) : IUnitOfWork
    {
        public async Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (TryTranslate(exception, out Exception translated))
            {
                DetachAdded();
                throw translated;
            }
        }

        private static bool TryTranslate(Exception exception, out Exception translated)
        {
            translated = exception;
            PostgresException? postgres = FindPostgres(exception);
            if (postgres is null || postgres.SqlState != PostgresErrorCodes.UniqueViolation || postgres.ConstraintName is null)
            {
                return false;
            }

            if (postgres.ConstraintName == IdentityConstraints.Email)
            {
                translated = new UniqueEmailException();
                return true;
            }

            if (postgres.ConstraintName == IdentityConstraints.OneOwner)
            {
                translated = new UniqueOwnerException();
                return true;
            }

            return false;
        }

        private static PostgresException? FindPostgres(Exception exception)
        {
            Exception? current = exception;
            while (current is not null)
            {
                if (current is PostgresException postgres)
                {
                    return postgres;
                }

                current = current.InnerException;
            }

            return null;
        }

        private void DetachAdded()
        {
            var matched = new List<EntityEntry>();
            foreach (EntityEntry entry in context.ChangeTracker.Entries())
            {
                if (entry.State == EntityState.Added)
                {
                    matched.Add(entry);
                }
            }

            foreach (EntityEntry entry in matched)
            {
                entry.State = EntityState.Detached;
            }
        }
    }
}