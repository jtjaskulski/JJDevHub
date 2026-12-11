using Identity.Infrastructure.Persistence;

using JJDevHub.Audit;

using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Adapters
{
    public sealed class EfAuditLog(IdentityDbContext context) : IAuditLog
    {
        public async Task AppendAsync(AuditDraft draft, CancellationToken cancellationToken)
        {
            string previousHash = await PreviousHashAsync(draft, cancellationToken);
            context.AuditEntries.Add(AuditEntry.Create(
                draft.OccurredAt,
                draft.Actor,
                draft.Action,
                draft.EntityType,
                draft.EntityId,
                draft.Before,
                draft.After,
                draft.CorrelationId,
                previousHash));
        }

        public async Task<IReadOnlyList<AuditEntry>> ListAsync(CancellationToken cancellationToken)
        {
            return await context.AuditEntries
                .AsNoTracking()
                .OrderBy(entry => entry.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken)
        {
            List<AuditEntry> entries = await context.AuditEntries
                .AsNoTracking()
                .OrderBy(entry => entry.Id)
                .ToListAsync(cancellationToken);
            AuditLink[] links = entries.Select(entry => entry.ToLink()).ToArray();
            return AuditChain.Verify(links);
        }

        private async Task<string> PreviousHashAsync(AuditDraft draft, CancellationToken cancellationToken)
        {
            AuditEntry? pending = context.ChangeTracker.Entries<AuditEntry>()
                .Where(entry => entry.State == EntityState.Added
                    && entry.Entity.EntityType == draft.EntityType
                    && entry.Entity.EntityId == draft.EntityId)
                .Select(entry => entry.Entity)
                .LastOrDefault();
            if (pending is not null)
            {
                return pending.Hash;
            }

            string? stored = await context.AuditEntries
                .Where(entry => entry.EntityType == draft.EntityType && entry.EntityId == draft.EntityId)
                .OrderByDescending(entry => entry.Id)
                .Select(entry => entry.Hash)
                .FirstOrDefaultAsync(cancellationToken);
            return stored ?? AuditChain.Genesis;
        }
    }
}