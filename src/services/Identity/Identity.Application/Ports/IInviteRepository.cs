using Identity.Domain;

namespace Identity.Application.Ports
{
    public interface IInviteRepository
    {
        Task AddAsync(Invite invite, CancellationToken cancellationToken);

        Task<Invite?> FindByCodeAsync(string code, CancellationToken cancellationToken);
    }
}