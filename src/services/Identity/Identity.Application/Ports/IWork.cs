namespace Identity.Application.Ports
{
    public interface IWork : IAsyncDisposable
    {
        Task CommitAsync(CancellationToken cancellationToken);
    }
}
