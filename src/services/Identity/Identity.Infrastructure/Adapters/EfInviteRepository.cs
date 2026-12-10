using Identity.Application.Ports;
using Identity.Domain;
using Identity.Infrastructure.Persistence;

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
    }
}