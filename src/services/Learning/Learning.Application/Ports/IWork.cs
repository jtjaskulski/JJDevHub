namespace Learning.Application.Ports
{
    public interface IWork : IAsyncDisposable
    {
        Task CommitAsync(CancellationToken cancellationToken);
    }
}
