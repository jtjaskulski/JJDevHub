using Identity.Domain;

namespace Identity.Application.Ports
{
    public interface IAccountRepository
    {
        Task AddAsync(Account account, CancellationToken cancellationToken);

        Task<Account?> FindOwnerAsync(CancellationToken cancellationToken);

        Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken);

        Task<Account?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    }
}