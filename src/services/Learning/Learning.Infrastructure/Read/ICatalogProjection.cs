namespace Learning.Infrastructure.Read
{
    public interface ICatalogProjection
    {
        Task<bool> ApplyAsync(Guid messageId, CatalogRow row, CancellationToken cancellationToken);
    }
}