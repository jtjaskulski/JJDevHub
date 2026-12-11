using Cv.Application.Ports;

namespace Cv.Infrastructure.Persistence
{
    public sealed class CvUnitOfWork(CvWrite write) : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return write.SaveChangesAsync(cancellationToken);
        }
    }
}