using JJDevHub.Shared.Kernel;

using News.Domain;

namespace News.Application
{
    public static class ArticleText
    {
        public static Result<LocalizedText> Title(string? polish, string? english)
        {
            return LocalizedText.Create(polish, english);
        }

        public static Result<LocalizedText> Body(string? polish, string? english)
        {
            if (string.IsNullOrWhiteSpace(polish) && string.IsNullOrWhiteSpace(english))
            {
                return Result<LocalizedText>.Ok(LocalizedText.Empty);
            }

            return LocalizedText.Create(polish, english);
        }
    }
}