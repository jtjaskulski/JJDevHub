using Cv.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Cv.Domain.Tests
{
    public sealed class SkillTests
    {
        [Fact]
        public void Revise_skill_slug_returns_frozen()
        {
            Skill skill = Created("daily");

            Result revised = skill.Revise(Slug.Create("java").Value, Level.Create("daily").Value, Clock());

            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Code.ShouldBe("cv.skill.slug_frozen");
            skill.TechnologySlug.Value.ShouldBe("dotnet");
            skill.UncommittedEvents.Count.ShouldBe(1);
            skill.UncommittedEvents[0].ShouldBeOfType<SkillCreated>().TechnologySlug.Value.ShouldBe("dotnet");
        }

        [Fact]
        public void Revise_same_slug_updates_level_and_keeps_dotnet()
        {
            Skill skill = Created("daily");

            Result revised = skill.Revise(skill.TechnologySlug, Level.Create("expert").Value, Clock());

            revised.IsSuccess.ShouldBeTrue();
            skill.Level.Value.ShouldBe("expert");
            skill.TechnologySlug.Value.ShouldBe("dotnet");
            skill.UncommittedEvents.Count.ShouldBe(2);
        }

        [Fact]
        public void Level_with_markup_is_invalid()
        {
            Result<Level> level = Level.Create("<b>biegly</b>");

            level.IsSuccess.ShouldBeFalse();
            level.Error.Code.ShouldBe("cv.skill.level_invalid");
        }

        [Fact]
        public void Remove_appends_removed_event_and_keeps_slug()
        {
            Skill skill = Created("daily");

            Result removed = skill.Remove(Clock());
            Result again = skill.Remove(Clock());

            removed.IsSuccess.ShouldBeTrue();
            skill.IsRemoved.ShouldBeTrue();
            skill.TechnologySlug.Value.ShouldBe("dotnet");
            skill.UncommittedEvents.Count.ShouldBe(2);
            skill.UncommittedEvents[1].ShouldBeOfType<SkillRemoved>();
            again.IsSuccess.ShouldBeFalse();
            again.Error.Code.ShouldBe("cv.skill.removed");
            skill.UncommittedEvents.Count.ShouldBe(2);
        }

        [Fact]
        public void Revise_after_remove_returns_removed()
        {
            Skill skill = Created("daily");
            skill.Remove(Clock());

            Result revised = skill.Revise(skill.TechnologySlug, Level.Create("expert").Value, Clock());

            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Code.ShouldBe("cv.skill.removed");
            skill.UncommittedEvents.Count.ShouldBe(2);
        }

        [Fact]
        public void Replay_keeps_slug_and_level()
        {
            Skill source = Created("daily");
            source.Revise(source.TechnologySlug, Level.Create("expert").Value, Clock());
            Skill replayed = Skill.Blank(source.Id);

            replayed.Replay(source.UncommittedEvents);

            replayed.TechnologySlug.Value.ShouldBe("dotnet");
            replayed.Level.Value.ShouldBe("expert");
            replayed.Version.ShouldBe(2);
            replayed.UncommittedEvents.Count.ShouldBe(0);
        }

        private static Skill Created(string level)
        {
            Result<Skill> skill = Skill.Create(Slug.Create("dotnet").Value, Level.Create(level).Value, Clock());
            skill.IsSuccess.ShouldBeTrue();
            return skill.Value;
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 16, 0, 0, TimeSpan.Zero));
        }
    }
}