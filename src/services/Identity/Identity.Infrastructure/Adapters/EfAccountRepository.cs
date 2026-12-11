using Identity.Application.Ports;
using Identity.Domain;
using Identity.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Identity.Infrastructure.Adapters
{
    public sealed class EfAccountRepository(IdentityDbContext context) : IAccountRepository
    {
        public Task AddAsync(Account account, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context.Accounts.Add(account);
            return Task.CompletedTask;
        }

        public Task<Account?> FindOwnerAsync(CancellationToken cancellationToken)
        {
            return context.Accounts.SingleOrDefaultAsync(
                account => account.Role == Account.Owner,
                cancellationToken);
        }

        public Task<Account?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            string normalized = Account.NormalizeEmail(email);
            if (normalized.Length == 0)
            {
                return Task.FromResult<Account?>(null);
            }

            return context.Accounts.SingleOrDefaultAsync(
                account => account.Email == normalized,
                cancellationToken);
        }

        public Task<Account?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return context.Accounts.SingleOrDefaultAsync(account => account.Id == id, cancellationToken);
        }
    }
}