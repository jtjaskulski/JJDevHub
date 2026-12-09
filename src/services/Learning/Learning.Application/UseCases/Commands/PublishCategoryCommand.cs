namespace Learning.Application.UseCases.Commands
{
    public sealed record PublishCategoryCommand(
        string Slug,
        string TitlePl,
        string TitleEn);
}