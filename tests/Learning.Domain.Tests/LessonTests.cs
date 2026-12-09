using JJDevHub.Shared.Kernel;

using Learning.Domain;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Learning.Domain.Tests
{
    public sealed class LessonTests
    {
        private static readonly DateTimeOffset At = new(2026, 11, 27, 18, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Publish_body_over_limit_returns_too_long()
        {
            Result<Lesson> published = Lesson.Publish(
                SlugOf("intro"),
                TextOf("Wstęp", null),
                TextOf(new string('a', 200_001), "short"),
                SlugOf("basics"),
                Visibility.Public,
                0,
                Clock());

            published.IsSuccess.ShouldBeFalse();
            published.Error.Kind.ShouldBe(ResultErrorKind.Invalid);
            published.Error.Code.ShouldBe("learning.lesson.too_long");
        }

        [Fact]
        public void Publish_body_at_limit_is_allowed()
        {
            Result<Lesson> published = Lesson.Publish(
                SlugOf("intro"),
                TextOf("Wstęp", null),
                TextOf(new string('a', 200_000), null),
                SlugOf("basics"),
                Visibility.Public,
                1,
                Clock());

            published.IsSuccess.ShouldBeTrue();
            published.Value.Body.Polish.ShouldNotBeNull();
            published.Value.Body.Polish.Length.ShouldBe(200_000);
        }

        [Fact]
        public void Change_body_over_limit_returns_too_long()
        {
            Lesson lesson = Published();

            Result changed = lesson.ChangeBody(TextOf(new string('b', 200_001), null));

            changed.IsSuccess.ShouldBeFalse();
            changed.Error.Code.ShouldBe("learning.lesson.too_long");
            lesson.Body.Polish.ShouldBe("# Tytuł");
        }

        [Fact]
        public void Publish_one_culture_is_allowed()
        {
            Result<Lesson> published = Lesson.Publish(
                SlugOf("intro"),
                TextOf("Wstęp", null),
                TextOf("# Tylko polski", null),
                SlugOf("basics"),
                Visibility.Students,
                2,
                Clock());

            published.IsSuccess.ShouldBeTrue();
            published.Value.Body.Polish.ShouldBe("# Tylko polski");
            published.Value.Body.English.ShouldBeNull();
            published.Value.Visibility.ShouldBe(Visibility.Students);
        }

        [Fact]
        public void Publish_stores_order()
        {
            Result<Lesson> published = Lesson.Publish(
                SlugOf("intro"),
                TextOf("Wstęp", null),
                TextOf("# Tytuł", "# Title"),
                SlugOf("basics"),
                Visibility.Private,
                4,
                Clock());

            published.IsSuccess.ShouldBeTrue();
            published.Value.Order.ShouldBe(4);
        }

        [Fact]
        public void Complete_twice_keeps_the_first_timestamp()
        {
            StudentProgress progress = StudentProgress.Complete("student", SlugOf("intro"), At);

            StudentProgress again = progress.Complete(At.AddHours(2));

            again.ShouldBeSameAs(progress);
            again.CompletedAt.ShouldBe(At);
        }

        private static Lesson Published()
        {
            Result<Lesson> published = Lesson.Publish(
                SlugOf("intro"),
                TextOf("Wstęp", null),
                TextOf("# Tytuł", "# Title"),
                SlugOf("basics"),
                Visibility.Public,
                0,
                Clock());
            published.IsSuccess.ShouldBeTrue();
            return published.Value;
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(At);
        }

        private static Slug SlugOf(string value)
        {
            Result<Slug> slug = Slug.Create(value);
            slug.IsSuccess.ShouldBeTrue();
            return slug.Value;
        }

        private static LocalizedText TextOf(string? polish, string? english)
        {
            Result<LocalizedText> text = LocalizedText.Create(polish, english);
            text.IsSuccess.ShouldBeTrue();
            return text.Value;
        }
    }
}