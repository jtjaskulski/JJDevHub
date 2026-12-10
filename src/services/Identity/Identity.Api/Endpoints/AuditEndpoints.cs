using JJDevHub.Audit;
using JJDevHub.Auth;

namespace Identity.Api.Endpoints
{
    public static class AuditEndpoints
    {
        public static void Map(WebApplication app)
        {
            app.MapGet("/audit", ListAsync).RequireAuthorization(AuthRules.Owner);
            app.MapGet("/audit/verify", VerifyAsync).RequireAuthorization(AuthRules.Owner);
        }

        private static async Task<IResult> ListAsync(IAuditLog audit, CancellationToken cancellationToken)
        {
            IReadOnlyList<AuditEntry> entries = await audit.ListAsync(cancellationToken);
            return Results.Ok(entries);
        }

        private static async Task<IResult> VerifyAsync(IAuditLog audit, CancellationToken cancellationToken)
        {
            AuditVerification verification = await audit.VerifyAsync(cancellationToken);
            return Results.Ok(verification);
        }
    }
}