using Contact.Application.Ports;
using Contact.Infrastructure.Persistence;
using Contact.Infrastructure.Persistence.Rows;

using Microsoft.EntityFrameworkCore;

namespace Contact.Infrastructure.Adapters
{
    public sealed class EfPushDeliveries(ContactDbContext context) : IPushDeliveries
    {
        public async Task<PushDeliveryState?> FindAsync(Guid messageId, CancellationToken cancellationToken)
        {
            PushDeliveryRow? row = await context.PushDeliveries.FindAsync([messageId], cancellationToken);
            if (row is null)
            {
                return null;
            }

            return ToState(row);
        }

        public async Task<bool> TryClaimAsync(Guid messageId, string channel, CancellationToken cancellationToken)
        {
            PushDeliveryRow? existing = await context.PushDeliveries.FindAsync([messageId], cancellationToken);
            if (existing is not null)
            {
                return await ClaimExistingAsync(existing, cancellationToken);
            }

            var row = new PushDeliveryRow(messageId, channel, 1, null);
            context.PushDeliveries.Add(row);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException)
            {
                context.Entry(row).State = EntityState.Detached;
                PushDeliveryRow? winner = await context.PushDeliveries.FindAsync([messageId], cancellationToken);
                if (winner is null)
                {
                    throw;
                }

                return await ClaimExistingAsync(winner, cancellationToken);
            }
        }

        public async Task MarkSentAsync(Guid messageId, DateTimeOffset sentAt, CancellationToken cancellationToken)
        {
            PushDeliveryRow? row = await context.PushDeliveries.FindAsync([messageId], cancellationToken);
            if (row is null)
            {
                throw new InvalidOperationException("Brak wiersza push_delivery.");
            }

            row.Send(sentAt);
            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task MarkSkippedAsync(Guid messageId, string channel, DateTimeOffset skippedAt, CancellationToken cancellationToken)
        {
            PushDeliveryRow? row = await context.PushDeliveries.FindAsync([messageId], cancellationToken);
            if (row is null)
            {
                context.PushDeliveries.Add(new PushDeliveryRow(messageId, channel, 0, skippedAt));
            }
            else
            {
                row.Skip(channel, skippedAt);
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        private async Task<bool> ClaimExistingAsync(PushDeliveryRow existing, CancellationToken cancellationToken)
        {
            if (existing.SentAt is not null || existing.SkippedAt is not null)
            {
                return false;
            }

            existing.Attempt();
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static PushDeliveryState ToState(PushDeliveryRow row)
        {
            return new PushDeliveryState(row.MessageId, row.Channel, row.SentAt, row.SkippedAt, row.Attempts);
        }
    }
}