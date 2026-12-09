using JJDevHub.Shared.Kernel;

namespace Learning.Domain
{
    public sealed class Lesson : PublishedEntry
    {
        private const int MaxBodyLength = 200_000;

        private Lesson(
            Guid id,
            Slug slug,
            LocalizedText title,
            LocalizedText body,
            Slug courseSlug,
            Visibility visibility,
            int order,
            DateTimeOffset publishedAt)
            : base(id, slug, title, publishedAt)
        {
            Body = body;
            CourseSlug = courseSlug;
            Visibility = visibility;
            Order = order;
        }

        private Lesson()
        {
            Body = LocalizedText.Empty;
        }

        public LocalizedText Body { get; private set; }

        public Slug CourseSlug { get; }

        public Visibility Visibility { get; private set; }

        public int Order { get; private set; }

        public static Result<Lesson> Publish(
            Slug slug,
            LocalizedText title,
            LocalizedText body,
            Slug courseSlug,
            Visibility visibility,
            int order,
            TimeProvider clock)
        {
            if (title.IsBlank)
            {
                return Result<Lesson>.Fail(ResultErrorKind.Invalid, "learning.title.blank");
            }

            if (body.IsBlank)
            {
                return Result<Lesson>.Fail(ResultErrorKind.Invalid, "learning.lesson.body_blank");
            }

            Result length = EnsureLength(body);
            if (!length.IsSuccess)
            {
                return Result<Lesson>.Fail(length.Error);
            }

            var lesson = new Lesson(
                Guid.CreateVersion7(),
                slug,
                title,
                body,
                courseSlug,
                visibility,
                order,
                clock.GetUtcNow());
            return Result<Lesson>.Ok(lesson);
        }

        public Result ChangeBody(LocalizedText body)
        {
            if (body.IsBlank)
            {
                return Result.Fail(ResultErrorKind.Invalid, "learning.lesson.body_blank");
            }

            Result length = EnsureLength(body);
            if (!length.IsSuccess)
            {
                return length;
            }

            Body = body;
            return Result.Ok();
        }

        public Result ChangeVisibility(Visibility visibility)
        {
            Visibility = visibility;
            return Result.Ok();
        }

        public Result ChangeOrder(int order)
        {
            Order = order;
            return Result.Ok();
        }

        private static Result EnsureLength(LocalizedText body)
        {
            if (Count(body.Polish) > MaxBodyLength || Count(body.English) > MaxBodyLength)
            {
                return Result.Fail(ResultErrorKind.Invalid, "learning.lesson.too_long");
            }

            return Result.Ok();
        }

        private static int Count(string? text)
        {
            if (text is null)
            {
                return 0;
            }

            return text.Length;
        }
    }
}