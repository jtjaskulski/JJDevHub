namespace Cv.Application.ReadModels
{
    public interface ICvQueries
    {
        Task<PublicCv> ReadPublicAsync(CancellationToken cancellationToken);

        Task<ManagedCv> ReadManagedAsync(CancellationToken cancellationToken);
    }
}