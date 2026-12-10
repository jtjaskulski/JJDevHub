using System.Buffers.Text;

using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Identity.Domain.Tests
{
    public sealed class InviteTests
    {
        private static readonly DateTimeOffset At = new(2026, 12, 10, 18, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Consume_twice_returns_consumed()
        {
            Invite invite = Issued(Clock());

            Result first = invite.Consume(Clock());
            Result second = invite.Consume(Clock());

            first.IsSuccess.ShouldBeTrue();
            second.IsSuccess.ShouldBeFalse();
            second.Error.Kind.ShouldBe(ResultErrorKind.Conflict);
            second.Error.Code.ShouldBe("identity.invite.consumed");
        }

        [Fact]
        public void Issue_sets_expiry_seven_days_and_student_role()
        {
            FakeTimeProvider clock = Clock();

            Result<Invite> issued = Invite.Issue(Code(Invite.MinimumCodeBytes), clock);

            issued.IsSuccess.ShouldBeTrue();
            issued.Value.Role.ShouldBe(Account.Student);
            issued.Value.ExpiresAt.ShouldBe(At.AddDays(7));
            issued.Value.ConsumedAt.ShouldBeNull();
            issued.Value.Version.ShouldBe(1);
        }

        [Fact]
        public void Issue_short_code_returns_short()
        {
            Result<Invite> issued = Invite.Issue(Code(16), Clock());

            issued.IsSuccess.ShouldBeFalse();
            issued.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            issued.Error.Code.ShouldBe("identity.code.short");
        }

        [Fact]
        public void Issue_invalid_code_returns_invalid()
        {
            Result<Invite> issued = Invite.Issue("!!!", Clock());

            issued.IsSuccess.ShouldBeFalse();
            issued.Error.Code.ShouldBe("identity.code.invalid");
        }

        [Fact]
        public void Consume_at_expiry_returns_expired()
        {
            FakeTimeProvider clock = Clock();
            Invite invite = Issued(clock);
            clock.SetUtcNow(invite.ExpiresAt);

            Result consumed = invite.Consume(clock);

            consumed.IsSuccess.ShouldBeFalse();
            consumed.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            consumed.Error.Code.ShouldBe("identity.invite.expired");
            invite.ConsumedAt.ShouldBeNull();
        }

        [Fact]
        public void Consume_before_expiry_sets_consumed_at()
        {
            FakeTimeProvider clock = Clock();
            Invite invite = Issued(clock);
            DateTimeOffset at = invite.ExpiresAt.AddTicks(-1);
            clock.SetUtcNow(at);

            Result consumed = invite.Consume(clock);

            consumed.IsSuccess.ShouldBeTrue();
            invite.ConsumedAt.ShouldBe(at);
        }

        [Fact]
        public void Consume_after_use_stays_consumed_when_later_expired()
        {
            FakeTimeProvider clock = Clock();
            Invite invite = Issued(clock);
            invite.Consume(clock).IsSuccess.ShouldBeTrue();
            DateTimeOffset consumedAt = invite.ConsumedAt.ShouldNotBeNull();
            clock.SetUtcNow(invite.ExpiresAt.AddDays(1));

            Result again = invite.Consume(clock);

            again.Error.Code.ShouldBe("identity.invite.consumed");
            invite.ConsumedAt.ShouldBe(consumedAt);
        }

        [Fact]
        public void ToString_omits_code()
        {
            Invite invite = Issued(Clock());

            invite.ToString().Contains(invite.Code, StringComparison.Ordinal).ShouldBeFalse();
        }

        private static Invite Issued(FakeTimeProvider clock)
        {
            Result<Invite> issued = Invite.Issue(Code(Invite.MinimumCodeBytes), clock);
            issued.IsSuccess.ShouldBeTrue();
            return issued.Value;
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(At);
        }

        private static string Code(int bytes)
        {
            return Base64Url.EncodeToString(new byte[bytes]);
        }
    }
}