namespace News.Application.UseCases.Commands
{
    public sealed record ReviseArticleCommand(
        string Slug,
        int ExpectedVersion,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility);
}