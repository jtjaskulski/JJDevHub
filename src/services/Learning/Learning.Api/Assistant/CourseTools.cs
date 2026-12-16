using System.Text;

using JJDevHub.Shared.Kernel;

using Learning.Application.ReadModels;
using Learning.Domain;

using Microsoft.Extensions.AI;

namespace Learning.Api.Assistant
{
    public static class CourseTools
    {
        public const string Outline = "GetCourseOutline";

        public const string Excerpt = "GetLessonExcerpt";

        private const int ExcerptLimit = 1500;

        public static IReadOnlyList<AIFunction> Create(
            IReadQueries read,
            VisibilityScope scope,
            ContentLanguage language,
            IList<string> used)
        {
            AIFunction outline = AIFunctionFactory.Create(
                (string slug, CancellationToken cancellationToken) =>
                    OutlineAsync(read, scope, language, slug, used, cancellationToken),
                Outline,
                "Zwraca spis lekcji kursu widocznych dla pytającego.");
            AIFunction excerpt = AIFunctionFactory.Create(
                (string slug, CancellationToken cancellationToken) =>
                    ExcerptAsync(read, scope, language, slug, used, cancellationToken),
                Excerpt,
                "Zwraca skrót lekcji widocznej dla pytającego.");
            return [outline, excerpt];
        }

        private static async Task<string> OutlineAsync(
            IReadQueries read,
            VisibilityScope scope,
            ContentLanguage language,
            string slug,
            IList<string> used,
            CancellationToken cancellationToken)
        {
            used.Add(Outline);
            Result<Slug> parsed = Slug.Create(slug);
            if (!parsed.IsSuccess)
            {
                return "invalid slug";
            }

            (CourseDetail Detail, int Version)? course = await read.FindCourseAsync(
                parsed.Value.Value,
                scope,
                language,
                cancellationToken);
            if (course is null)
            {
                return "not found";
            }

            IReadOnlyList<LessonOutline> lessons = await read.ListLessonOutlinesAsync(
                parsed.Value.Value,
                scope,
                language,
                cancellationToken);
            return Format(lessons);
        }

        private static async Task<string> ExcerptAsync(
            IReadQueries read,
            VisibilityScope scope,
            ContentLanguage language,
            string slug,
            IList<string> used,
            CancellationToken cancellationToken)
        {
            used.Add(Excerpt);
            Result<Slug> parsed = Slug.Create(slug);
            if (!parsed.IsSuccess)
            {
                return "invalid slug";
            }

            (LessonDetail Detail, int Version)? lesson = await read.FindLessonAsync(
                parsed.Value.Value,
                scope,
                language,
                cancellationToken);
            if (lesson is null)
            {
                return "not found";
            }

            return ExcerptOf(lesson.Value.Detail.Html);
        }

        private static string Format(IReadOnlyList<LessonOutline> lessons)
        {
            var builder = new StringBuilder();
            foreach (LessonOutline lesson in lessons)
            {
                if (builder.Length > 0)
                {
                    builder.Append('\n');
                }

                builder.Append(lesson.Slug);
                builder.Append(' ');
                builder.Append(lesson.Title);
            }

            return builder.ToString();
        }

        private static string ExcerptOf(string html)
        {
            var builder = new StringBuilder();
            bool tag = false;
            foreach (char character in html)
            {
                if (character == '<')
                {
                    tag = true;
                    continue;
                }

                if (character == '>')
                {
                    tag = false;
                    continue;
                }

                if (!tag)
                {
                    builder.Append(character);
                }
            }

            string text = builder.ToString().Trim();
            if (text.Length <= ExcerptLimit)
            {
                return text;
            }

            return text[..ExcerptLimit];
        }
    }
}
