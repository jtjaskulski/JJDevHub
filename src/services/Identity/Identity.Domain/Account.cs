using JJDevHub.Shared.Kernel;

namespace Identity.Domain
{
    public sealed class Account : Entity
    {
        public const string Owner = "owner";

        public const string Student = "student";

        private Account(Guid id, string email, string passwordHash, string role, DateTimeOffset createdAt)
            : base(id)
        {
            Email = email;
            PasswordHash = passwordHash;
            Role = role;
            CreatedAt = createdAt;
            Version = 1;
        }

        private Account()
            : base(Guid.Empty)
        {
            Email = "";
            PasswordHash = "";
            Role = "";
            Version = 1;
        }

        public string Email { get; }

        public string PasswordHash { get; }

        public string Role { get; }

        public DateTimeOffset CreatedAt { get; }

        public int Version { get; private set; }

        public static string NormalizeEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return "";
            }

            return email.Trim().ToLowerInvariant();
        }

        public static Result<Account> Create(string email, string passwordHash, string role, TimeProvider clock)
        {
            string normalized = NormalizeEmail(email);
            if (normalized.Length == 0)
            {
                return Result<Account>.Fail(ResultErrorKind.Invalid, "identity.email.blank");
            }

            if (string.IsNullOrWhiteSpace(passwordHash))
            {
                return Result<Account>.Fail(ResultErrorKind.Invalid, "identity.hash.blank");
            }

            if (role != Owner && role != Student)
            {
                return Result<Account>.Fail(ResultErrorKind.Invalid, "identity.role.unknown");
            }

            var account = new Account(Guid.CreateVersion7(), normalized, passwordHash, role, clock.GetUtcNow());
            return Result<Account>.Ok(account);
        }

        public override string ToString()
        {
            return "Account " + Id + " " + Email;
        }
    }
}