namespace News.Application.UseCases.Commands
{
    public sealed record CreateArticleCommand(
        string Slug,
        string TitlePl,
        string TitleEn,
        string BodyPl,
        string BodyEn,
        string Visibility);
}