using JJDevHub.Shared.Kernel;

namespace JJDevHub.Audit
{
    public static class AuditActors
    {
        public const string Seed = "system:seed";

        public static Result Require(string? actor, string code)
        {
            if (string.IsNullOrWhiteSpace(actor))
            {
                return Result.Fail(ResultErrorKind.Invalid, code);
            }

            return Result.Ok();
        }
    }
}