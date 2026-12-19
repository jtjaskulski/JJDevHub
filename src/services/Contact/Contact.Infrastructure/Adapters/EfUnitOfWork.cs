using Contact.Application.Ports;
using Contact.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Contact.Infrastructure.Adapters
{
    public sealed class EfUnitOfWork(ContactDbContext context) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return context.SaveChangesAsync(cancellationToken);
        }
    }
}