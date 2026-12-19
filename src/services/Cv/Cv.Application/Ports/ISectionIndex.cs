using JJDevHub.Shared.Kernel;

namespace Cv.Application.Ports
{
    public interface ISectionIndex
    {
        Task<SectionPointer?> FindAsync(Guid id, CancellationToken cancellationToken);

        Task<SectionPointer?> FindProfileAsync(CancellationToken cancellationToken);

        Task<Result> InsertAsync(SectionPointer pointer, CancellationToken cancellationToken);
    }
}