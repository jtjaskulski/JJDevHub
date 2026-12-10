namespace JJDevHub.Audit
{
    public sealed record AuditVerification(bool IsValid, int CheckedCount, long? FirstBrokenId);
}