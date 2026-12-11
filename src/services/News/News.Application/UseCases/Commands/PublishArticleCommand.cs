namespace News.Application.UseCases.Commands
{
    public sealed record PublishArticleCommand(string Slug, int ExpectedVersion);
}