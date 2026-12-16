using Contact.Application.Ports;
using Contact.Application.UseCases.Handlers;
using Contact.Infrastructure.Memory;

using Shouldly;

namespace Contact.Push.Tests
{
    public sealed class DuplicateTests
    {
        [Fact]
        public async Task Second_delivery_does_not_call_fcm()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid id = Guid.CreateVersion7();
            var deliveries = new MemoryPushDeliveries();
            await deliveries.TryClaimAsync(id, "recruiters", cancellationToken);
            await deliveries.MarkSentAsync(id, DateTimeOffset.UtcNow, cancellationToken);
            var sender = new CountingSender();
            var devices = new MemoryDeviceTokens();
            await devices.SaveAsync("owner-1", "token-a", "android", DateTimeOffset.UtcNow, cancellationToken);
            var handler = new DeliverPushHandler(deliveries, devices, sender, TimeProvider.System);

            await handler.HandleAsync(PushSamples.Recruiter(id, "Ada", "ada@example.com", "Dzień dobry"), cancellationToken);

            sender.Calls.ShouldBe(0);
        }

        [Fact]
        public async Task Missing_token_sets_skipped_and_does_not_throw()
        {
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid id = Guid.CreateVersion7();
            var deliveries = new MemoryPushDeliveries();
            var sender = new CountingSender();
            var handler = new DeliverPushHandler(deliveries, new MemoryDeviceTokens(), sender, TimeProvider.System);

            await handler.HandleAsync(PushSamples.Recruiter(id, "Ada", "ada@example.com", "Dzień dobry"), cancellationToken);

            sender.Calls.ShouldBe(0);
            PushDeliveryState? state = await deliveries.FindAsync(id, cancellationToken);
            state.ShouldNotBeNull();
            state.SkippedAt.ShouldNotBeNull();
            state.SentAt.ShouldBeNull();
        }
    }
}