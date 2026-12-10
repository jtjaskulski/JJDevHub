using JJDevHub.Audit;

namespace JJDevHub.Testing
{
    public sealed class MemoryAudit : IAuditLog
    {
        public Task AppendAsync(AuditDraft draft, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<AuditEntry>> ListAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<AuditEntry>>([]);
        }

        public Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new AuditVerification(true, 0, null));
        }
    }
}