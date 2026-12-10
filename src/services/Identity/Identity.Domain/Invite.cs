using System.Buffers;
using System.Buffers.Text;

using JJDevHub.Shared.Kernel;

namespace Identity.Domain
{
    public sealed class Invite : Entity
    {
        public const int MinimumCodeBytes = 32;

        private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

        private Invite(Guid id, string code, DateTimeOffset expiresAt)
            : base(id)
        {
            Code = code;
            Role = Account.Student;
            ExpiresAt = expiresAt;
            Version = 1;
        }

        private Invite()
            : base(Guid.Empty)
        {
            Code = "";
            Role = Account.Student;
            Version = 1;
        }

        public string Code { get; }

        public string Role { get; }

        public DateTimeOffset ExpiresAt { get; }

        public DateTimeOffset? ConsumedAt { get; private set; }

        public int Version { get; private set; }

        public static Result<Invite> Issue(string code, TimeProvider clock)
        {
            CodeMeasure measure = Measure(code);
            if (measure == CodeMeasure.Invalid)
            {
                return Result<Invite>.Fail(ResultErrorKind.Invalid, "identity.code.invalid");
            }

            if (measure == CodeMeasure.Short)
            {
                return Result<Invite>.Fail(ResultErrorKind.Invalid, "identity.code.short");
            }

            var invite = new Invite(Guid.CreateVersion7(), code, clock.GetUtcNow().Add(Lifetime));
            return Result<Invite>.Ok(invite);
        }

        public Result Consume(TimeProvider clock)
        {
            if (ConsumedAt is not null)
            {
                return Result.Fail(ResultErrorKind.Conflict, "identity.invite.consumed");
            }

            DateTimeOffset now = clock.GetUtcNow();
            if (now >= ExpiresAt)
            {
                return Result.Fail(ResultErrorKind.Invalid, "identity.invite.expired");
            }

            ConsumedAt = now;
            return Result.Ok();
        }

        public override string ToString()
        {
            return "Invite " + Id;
        }

        private static CodeMeasure Measure(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return CodeMeasure.Invalid;
            }

            int max = Base64Url.GetMaxDecodedLength(code.Length);
            byte[] buffer = new byte[max];
            OperationStatus status = Base64Url.DecodeFromChars(code, buffer, out _, out int written);
            if (status != OperationStatus.Done)
            {
                return CodeMeasure.Invalid;
            }

            if (written < MinimumCodeBytes)
            {
                return CodeMeasure.Short;
            }

            return CodeMeasure.Valid;
        }

        private enum CodeMeasure
        {
            Invalid,
            Short,
            Valid
        }
    }
}