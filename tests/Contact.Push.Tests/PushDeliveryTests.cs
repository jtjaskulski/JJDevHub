using Contact.Application.Ports;
using Contact.Application.Push;
using Contact.Application.UseCases.Handlers;
using Contact.Infrastructure.Memory;
using Contact.Infrastructure.Push;

using Shouldly;

namespace Contact.Push.Tests
{
    public sealed class PushDeliveryTests
    {
        [Fact]
        public async Task Disabled_push_logs_skipped_and_does_not_call_fcm()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid id = Guid.CreateVersion7();
            var log = new RecordingLog();
            using var sender = new FcmSender(new BlockingHandler(), null, false, log, TimeProvider.System);
            var deliveries = new MemoryPushDeliveries();
            var handler = new DeliverPushHandler(deliveries, new MemoryDeviceTokens(), sender, TimeProvider.System);

            await handler.HandleAsync(PushSamples.Recruiter(id, "Ada", "ada@example.com", "Dzień dobry"), cancellationToken);

            log.Lines.ShouldContain("push skipped");
            PushDeliveryState? state = await deliveries.FindAsync(id, cancellationToken);
            state.ShouldNotBeNull();
            state.SentAt.ShouldBeNull();
            state.SkippedAt.ShouldNotBeNull();
        }

        [Fact]
        public async Task Skipped_delivery_is_not_sent_again()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid id = Guid.CreateVersion7();
            var deliveries = new MemoryPushDeliveries();
            await deliveries.MarkSkippedAsync(id, PushChannels.Recruiters, DateTimeOffset.UtcNow, cancellationToken);
            var sender = new CountingSender();
            var devices = new MemoryDeviceTokens();
            await devices.SaveAsync("owner-1", "token-a", "android", DateTimeOffset.UtcNow, cancellationToken);
            var handler = new DeliverPushHandler(deliveries, devices, sender, TimeProvider.System);

            await handler.HandleAsync(PushSamples.Recruiter(id, "Ada", "ada@example.com", "Dzień dobry"), cancellationToken);

            sender.Calls.ShouldBe(0);
        }

        [Fact]
        public async Task Two_tokens_are_both_sent()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid id = Guid.CreateVersion7();
            var deliveries = new MemoryPushDeliveries();
            var devices = new MemoryDeviceTokens();
            DateTimeOffset now = DateTimeOffset.UtcNow;
            await devices.SaveAsync("owner-1", "token-b", "ios", now, cancellationToken);
            await devices.SaveAsync("owner-1", "token-a", "android", now, cancellationToken);
            var sender = new CountingSender();
            var handler = new DeliverPushHandler(deliveries, devices, sender, TimeProvider.System);

            await handler.HandleAsync(PushSamples.Recruiter(id, "Ada", "ada@example.com", "Dzień dobry"), cancellationToken);

            sender.Calls.ShouldBe(2);
            sender.Notices.Select(notice => notice.Token).OrderBy(token => token, StringComparer.Ordinal).ShouldBe(["token-a", "token-b"]);
            PushDeliveryState? state = await deliveries.FindAsync(id, cancellationToken);
            state.ShouldNotBeNull();
            state.SentAt.ShouldNotBeNull();
        }

        [Fact]
        public async Task Fcm_failure_leaves_sent_at_empty()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid id = Guid.CreateVersion7();
            var deliveries = new MemoryPushDeliveries();
            var devices = new MemoryDeviceTokens();
            await devices.SaveAsync("owner-1", "token-a", "android", DateTimeOffset.UtcNow, cancellationToken);
            var sender = new CountingSender { ThrowOnSend = true };
            var handler = new DeliverPushHandler(deliveries, devices, sender, TimeProvider.System);

            await Should.ThrowAsync<InvalidOperationException>(() => handler.HandleAsync(
                PushSamples.Recruiter(id, "Ada", "ada@example.com", "Dzień dobry"),
                cancellationToken));

            sender.Calls.ShouldBe(1);
            PushDeliveryState? state = await deliveries.FindAsync(id, cancellationToken);
            state.ShouldNotBeNull();
            state.SentAt.ShouldBeNull();
        }

        [Fact]
        public async Task Unknown_type_does_not_call_fcm()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var sender = new CountingSender();
            var handler = new DeliverPushHandler(new MemoryPushDeliveries(), new MemoryDeviceTokens(), sender, TimeProvider.System);

            bool known = await handler.HandleAsync(new PushFact(Guid.CreateVersion7(), "contact.other.v1", "{}"), cancellationToken);

            known.ShouldBeFalse();
            sender.Calls.ShouldBe(0);
        }

        [Fact]
        public async Task Student_and_recruiter_use_different_channels()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            var devices = new MemoryDeviceTokens();
            await devices.SaveAsync("owner-1", "token-a", "android", DateTimeOffset.UtcNow, cancellationToken);
            var sender = new CountingSender();
            var handler = new DeliverPushHandler(new MemoryPushDeliveries(), devices, sender, TimeProvider.System);

            await handler.HandleAsync(PushSamples.Student(Guid.CreateVersion7(), "Temat", "Treść"), cancellationToken);
            await handler.HandleAsync(PushSamples.Recruiter(Guid.CreateVersion7(), "Ada", "ada@example.com", "Dzień dobry"), cancellationToken);

            sender.Notices.Count.ShouldBe(2);
            sender.Notices[0].Channel.ShouldBe(PushChannels.Students);
            sender.Notices[0].Kind.ShouldBe(PushChannels.StudentKind);
            sender.Notices[1].Channel.ShouldBe(PushChannels.Recruiters);
            sender.Notices[1].Kind.ShouldBe(PushChannels.RecruiterKind);
        }

        private sealed class BlockingHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                throw new InvalidOperationException("HTTP");
            }
        }
    }
}