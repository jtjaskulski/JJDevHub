using Identity.Domain;
using Identity.Infrastructure.Persistence.Rows;

using JJDevHub.Audit;

using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Persistence
{
    public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
    {
        public DbSet<Account> Accounts => Set<Account>();

        public DbSet<Invite> Invites => Set<Invite>();

        public DbSet<RegistrationSaga> RegistrationSagas => Set<RegistrationSaga>();

        public DbSet<OutboxRow> OutboxMessages => Set<OutboxRow>();

        public DbSet<InboxRow> InboxMessages => Set<InboxRow>();

        public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        }
    }
}