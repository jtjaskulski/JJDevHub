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

        [Fact]
        public void Owner_and_student_requirements_have_titles()
        {
            ErrorTitles.For("learning.owner.required", "pl").ShouldBe("Zapis wymaga właściciela.");
            ErrorTitles.For("learning.owner.required", "en").ShouldBe("Writing requires the owner.");
            ErrorTitles.For("learning.student.required", "pl").ShouldBe("Ukończenie wymaga studenta.");
            ErrorTitles.For("learning.student.required", "en").ShouldBe("Completion requires a student.");
        }
    }
}