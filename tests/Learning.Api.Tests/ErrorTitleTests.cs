using Learning.Api.Endpoints;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class ErrorTitleTests
    {
        [Fact]
        public void Unknown_lesson_level_has_a_title()
        {
            ErrorTitles.For("learning.lesson.level_unknown", "pl").ShouldBe("Poziom lekcji jest nieznany.");
            ErrorTitles.For("learning.lesson.level_unknown", "en").ShouldBe("Lesson level is unknown.");
        }
    }
}