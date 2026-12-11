using Identity.Application.Ports;
using Identity.Domain;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Adapters
{
    public sealed class EfInviteRepository(IdentityDbContext context) : IInviteRepository
    {
        public Task AddAsync(Invite invite, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.Invites.Add(invite);
            return Task.CompletedTask;
        }

        public Task<Invite?> FindByCodeAsync(string code, CancellationToken cancellationToken)
        {
            return context.Invites.FirstOrDefaultAsync(invite => invite.Code == code, cancellationToken);
        }
    }
}