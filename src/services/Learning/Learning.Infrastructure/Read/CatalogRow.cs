namespace Learning.Infrastructure.Read
{
    public sealed record CatalogRow(
        string Kind,
        string Slug,
        string Payload,
        string Visibility,
        DateTimeOffset UpdatedAt,
        bool ForceUpdate);
}