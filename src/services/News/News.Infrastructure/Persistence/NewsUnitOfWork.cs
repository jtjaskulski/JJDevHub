using News.Application.Ports;

namespace News.Infrastructure.Persistence
{
    public sealed class NewsUnitOfWork(NewsWrite write) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return write.SaveChangesAsync(cancellationToken);
        }
    }
}