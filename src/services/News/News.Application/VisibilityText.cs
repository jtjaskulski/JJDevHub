using JJDevHub.Shared.Kernel;

using News.Domain;

namespace News.Application
{
    public static class VisibilityText
    {
        public static Result<Visibility> Parse(string? raw)
        {
            switch (raw)
            {
                case "public":
                    return Result<Visibility>.Ok(Visibility.Public);
                case "students":
                    return Result<Visibility>.Ok(Visibility.Students);
                case "private":
                    return Result<Visibility>.Ok(Visibility.Private);
                default:
                    return Result<Visibility>.Fail(ResultErrorKind.Invalid, "news.visibility.unknown");
            }
        }

        public static string Format(Visibility visibility)
        {
            switch (visibility)
            {
                case Visibility.Public:
                    return "public";
                case Visibility.Students:
                    return "students";
                case Visibility.Private:
                    return "private";
                default:
                    throw new InvalidOperationException("news.visibility.unknown");
            }
        }
    }
}