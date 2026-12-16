using Contact.Application.Ports;
using Contact.Infrastructure.Persistence;
using Contact.Infrastructure.Persistence.Rows;

using Microsoft.EntityFrameworkCore;

namespace Contact.Infrastructure.Adapters
{
    public sealed class EfDeviceTokens(ContactDbContext context) : IDeviceTokens
    {
        public async Task SaveAsync(
            string ownerSub,
            string token,
            string platform,
            DateTimeOffset registeredAt,
            CancellationToken cancellationToken)
        {
            DeviceTokenRow? row = await context.DeviceTokens.FindAsync([token], cancellationToken);
            if (row is null)
            {
                context.DeviceTokens.Add(new DeviceTokenRow(token, ownerSub, platform, registeredAt));
            }
            else
            {
                row.Reassign(ownerSub, platform, registeredAt);
            }

            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task RemoveAsync(string ownerSub, string token, CancellationToken cancellationToken)
        {
            DeviceTokenRow? row = await context.DeviceTokens.FindAsync([token], cancellationToken);
            if (row is null || row.OwnerSub != ownerSub)
            {
                return;
            }

            context.DeviceTokens.Remove(row);
            await context.SaveChangesAsync(cancellationToken);
        }

        public async Task<OwnerDevice?> FindAsync(string token, CancellationToken cancellationToken)
        {
            DeviceTokenRow? row = await context.DeviceTokens.FindAsync([token], cancellationToken);
            if (row is null)
            {
                return null;
            }

            return new OwnerDevice(row.Token, row.OwnerSub, row.Platform);
        }

        public async Task<IReadOnlyList<string>> ListTokensAsync(CancellationToken cancellationToken)
        {
            return await context.DeviceTokens
                .OrderBy(row => row.Token)
                .Select(row => row.Token)
                .ToListAsync(cancellationToken);
        }
    }
}