using System.Reflection;

using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Identity.Domain.Tests
{
    public sealed class AccountTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Create_does_not_accept_plaintext_password_parameter()
        {
            MethodInfo? method = typeof(Account).GetMethod(nameof(Account.Create));
            method.ShouldNotBeNull();
            foreach (ParameterInfo parameter in method.GetParameters())
            {
                string name = parameter.Name ?? "";
                name.ShouldNotBe("password");
                name.ShouldNotBe("plain");
                name.ShouldNotBe("plaintext");
                name.Contains("plain", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            }

            method.GetParameters().Select(parameter => parameter.Name).ShouldBe(["email", "passwordHash", "role", "clock"]);
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            typeof(Account).GetMethod("SetPassword", flags).ShouldBeNull();
        }

        [Fact]
        public void Create_blank_email_returns_blank()
        {
            Result<Account> created = Account.Create("   ", "hash-value", Account.Owner, Clock());

            created.IsSuccess.ShouldBeFalse();
            created.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            created.Error.Code.ShouldBe("identity.email.blank");
        }

        [Fact]
        public void Create_unknown_role_returns_unknown()
        {
            Result<Account> created = Account.Create("owner@example.com", "hash-value", "teacher", Clock());

            created.IsSuccess.ShouldBeFalse();
            created.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            created.Error.Code.ShouldBe("identity.role.unknown");
        }

        [Fact]
        public void Create_normalizes_email_and_stores_hash()
        {
            Result<Account> created = Account.Create(" Owner@Example.com ", "hash-value", Account.Student, Clock());

            created.IsSuccess.ShouldBeTrue();
            created.Value.Email.ShouldBe("owner@example.com");
            created.Value.PasswordHash.ShouldBe("hash-value");
            created.Value.Role.ShouldBe(Account.Student);
            created.Value.CreatedAt.ShouldBe(At);
            created.Value.Version.ShouldBe(1);
            created.Value.Id.ShouldNotBe(Guid.Empty);
        }

        [Fact]
        public void Create_blank_hash_returns_blank()
        {
            Result<Account> created = Account.Create("owner@example.com", "  ", Account.Owner, Clock());

            created.IsSuccess.ShouldBeFalse();
            created.Error.Code.ShouldBe("identity.hash.blank");
        }

        [Fact]
        public void ToString_omits_password_hash()
        {
            Account account = Account.Create("owner@example.com", "hash-value", Account.Owner, Clock()).Value;

            string text = account.ToString();
            text.Contains("hash-value", StringComparison.Ordinal).ShouldBeFalse();
            text.Contains(account.Id.ToString(), StringComparison.Ordinal).ShouldBeTrue();
            text.Contains(account.Email, StringComparison.Ordinal).ShouldBeTrue();
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(At);
        }
    }
}