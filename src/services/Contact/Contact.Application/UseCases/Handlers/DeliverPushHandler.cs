using Contact.Application.Ports;
using Contact.Application.Push;

namespace Contact.Application.UseCases.Handlers
{
    public sealed class DeliverPushHandler(
        IPushDeliveries deliveries,
        IDeviceTokens devices,
        IFcmSender sender,
        TimeProvider clock)
    {
        public async Task<bool> HandleAsync(PushFact fact, CancellationToken cancellationToken)
        {
            if (!PushNoticeFactory.TryDescribe(fact, out PushDraft? described) || described is null)
            {
                return false;
            }

            PushDeliveryState? existing = await deliveries.FindAsync(fact.MessageId, cancellationToken);
            if (IsFinished(existing))
            {
                return true;
            }

            if (!sender.Enabled)
            {
                await deliveries.MarkSkippedAsync(fact.MessageId, described.Channel, clock.GetUtcNow(), cancellationToken);
                sender.Skip();
                return true;
            }

            IReadOnlyList<string> tokens = await devices.ListTokensAsync(cancellationToken);
            if (tokens.Count == 0)
            {
                await deliveries.MarkSkippedAsync(fact.MessageId, described.Channel, clock.GetUtcNow(), cancellationToken);
                return true;
            }

            bool claimed = await deliveries.TryClaimAsync(fact.MessageId, described.Channel, cancellationToken);
            if (!claimed)
            {
                return true;
            }

            foreach (string token in tokens)
            {
                await sender.SendAsync(described.For(token), cancellationToken);
            }

            await deliveries.MarkSentAsync(fact.MessageId, clock.GetUtcNow(), cancellationToken);
            return true;
        }

        private static bool IsFinished(PushDeliveryState? state)
        {
            return state is { SentAt: not null } or { SkippedAt: not null };
        }
    }
}