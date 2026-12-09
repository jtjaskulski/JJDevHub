namespace Learning.Application.UseCases.Commands
{
    public sealed record ReviseCourseCommand(string Slug, int ExpectedVersion, string TitlePl, string TitleEn);
}