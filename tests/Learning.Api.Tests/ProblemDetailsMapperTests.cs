using JJDevHub.Shared.Kernel;

using Learning.Api.Endpoints;

using Shouldly;

namespace Learning.Api.Tests
{
    public sealed class ProblemDetailsMapperTests
    {
        [Fact]
        public void Blank_title_maps_to_422_and_localized_title()
        {
            var error = new ResultError(ResultErrorKind.Invalid, "learning.title.blank");
            ProblemDocument polish = ProblemDetailsMapper.Create(error, null, "abc");
            ProblemDocument english = ProblemDetailsMapper.Create(error, "en", "abc");
            ProblemDocument regional = ProblemDetailsMapper.Create(error, "en-US,en;q=0.8", "abc");
            ProblemDocument unknown = ProblemDetailsMapper.Create(error, "de", "abc");

            polish.Status.ShouldBe(422);
            polish.Type.ShouldBe("learning.title.blank");
            polish.Title.ShouldBe("Tytuł jest pusty.");
            english.Type.ShouldBe("learning.title.blank");
            english.Title.ShouldBe("Title is blank.");
            regional.Title.ShouldBe(english.Title);
            unknown.Title.ShouldBe(polish.Title);
        }
    }
}