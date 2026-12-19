using JJDevHub.Content;

namespace Learning.Infrastructure.Read
{
    public static class LessonHtml
    {
        public static string Render(string? markdown)
        {
            return MarkdownHtml.Render(markdown);
        }
    }
}