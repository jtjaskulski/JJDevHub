using JJDevHub.Audit;

namespace JJDevHub.Testing
{
    public sealed class RecordingAudit : IAuditLog
    {
        public List<AuditDraft> Drafts { get; } = [];

        public Task AppendAsync(AuditDraft draft, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Drafts.Add(draft);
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