namespace JJDevHub.Audit
{
    public interface IAuditLog
    {
        Task AppendAsync(AuditDraft draft, CancellationToken cancellationToken);

        Task<IReadOnlyList<AuditEntry>> ListAsync(CancellationToken cancellationToken);

        Task<AuditVerification> VerifyAsync(CancellationToken cancellationToken);
    }
}