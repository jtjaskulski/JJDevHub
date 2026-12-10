using System.Buffers.Text;

using Identity.Application.Tests.Memory;
using Identity.Application.UseCases;
using Identity.Application.UseCases.Commands;
using Identity.Application.UseCases.Handlers;
using Identity.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Identity.Application.Tests
{
    public sealed class IssueInviteHandlerTests
    {
        [Fact]
        public async Task Issue_two_calls_make_two_student_codes()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Harness harness = Harness.Create();

            Result<IssuedInvite> first = await harness.Handler.HandleAsync(new IssueInviteCommand(), cancellationToken);
            Result<IssuedInvite> second = await harness.Handler.HandleAsync(new IssueInviteCommand(), cancellationToken);

            first.IsSuccess.ShouldBeTrue();
            second.IsSuccess.ShouldBeTrue();
            first.Value.Role.ShouldBe(Account.Student);
            second.Value.Role.ShouldBe(Account.Student);
            first.Value.Code.ShouldNotBe(second.Value.Code);
            DecodedLength(first.Value.Code).ShouldBe(32);
            DecodedLength(second.Value.Code).ShouldBe(32);
            harness.Invites.Committed.Count.ShouldBe(2);
            string log = string.Join('\n', harness.Logger.Lines);
            log.Contains(first.Value.Code, StringComparison.Ordinal).ShouldBeFalse();
            log.Contains(second.Value.Code, StringComparison.Ordinal).ShouldBeFalse();
        }

        private static int DecodedLength(string code)
        {
            int max = Base64Url.GetMaxDecodedLength(code.Length);
            byte[] buffer = new byte[max];
            Base64Url.DecodeFromChars(code, buffer, out _, out int written);
            return written;
        }

        private sealed class Harness
        {
            private Harness(IssueInviteHandler handler, ScriptedInvites invites, ListLogger<IssueInviteHandler> logger)
            {
                Handler = handler;
                Invites = invites;
                Logger = logger;
            }

            public IssueInviteHandler Handler { get; }

            public ScriptedInvites Invites { get; }

            public ListLogger<IssueInviteHandler> Logger { get; }

            public static Harness Create()
            {
                var accounts = new ScriptedAccounts();
                var invites = new ScriptedInvites();
                var unitOfWork = new ScriptedUnitOfWork(accounts, invites);
                var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 10, 18, 0, 0, TimeSpan.Zero));
                var logger = new ListLogger<IssueInviteHandler>();
                var handler = new IssueInviteHandler(invites, unitOfWork, clock, logger);
                return new Harness(handler, invites, logger);
            }
        }
    }
}