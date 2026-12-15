using Cv.Domain;

using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Cv.Domain.Tests
{
    public sealed class SectionTests
    {
        [Fact]
        public void Event_names_match_the_section_facts()
        {
            EventName.For<ProfileCreated>().ShouldBe("cv.profile-created.v1");
            EventName.For<ProfileRevised>().ShouldBe("cv.profile-revised.v1");
            EventName.For<PositionCreated>().ShouldBe("cv.position-created.v1");
            EventName.For<PositionRevised>().ShouldBe("cv.position-revised.v1");
            EventName.For<ProjectCreated>().ShouldBe("cv.project-created.v1");
            EventName.For<ProjectRevised>().ShouldBe("cv.project-revised.v1");
            EventName.For<EducationCreated>().ShouldBe("cv.education-created.v1");
            EventName.For<EducationRevised>().ShouldBe("cv.education-revised.v1");
            EventName.For<ActivityCreated>().ShouldBe("cv.activity-created.v1");
            EventName.For<ActivityRevised>().ShouldBe("cv.activity-revised.v1");
            EventName.For<SkillCreated>().ShouldBe("cv.skill-created.v1");
            EventName.For<SkillRevised>().ShouldBe("cv.skill-revised.v1");
            EventName.For<SkillRemoved>().ShouldBe("cv.skill-removed.v1");
            EventName.For<LanguageCreated>().ShouldBe("cv.language-created.v1");
            EventName.For<LanguageRevised>().ShouldBe("cv.language-revised.v1");
            EventName.SchemaVersion<SkillRemoved>().ShouldBe(1);
        }

        [Fact]
        public void Project_stores_technology_slugs_and_rejects_a_duplicate()
        {
            Result<LocalizedText> text = LocalizedText.Create("Hub", "Hub");
            Slug dotnet = Slug.Create("dotnet").Value;
            Slug kafka = Slug.Create("kafka").Value;

            Result<Project> created = Project.Create(text.Value, [dotnet, kafka], Clock());
            Result<Project> duplicate = Project.Create(text.Value, [dotnet, dotnet], Clock());
            Result<Project> empty = Project.Create(text.Value, [], Clock());

            created.IsSuccess.ShouldBeTrue();
            created.Value.TechnologySlugs.Count.ShouldBe(2);
            created.Value.TechnologySlugs[0].Value.ShouldBe("dotnet");
            created.Value.TechnologySlugs[1].Value.ShouldBe("kafka");
            duplicate.IsSuccess.ShouldBeFalse();
            duplicate.Error.Code.ShouldBe("cv.project.slug_duplicate");
            empty.IsSuccess.ShouldBeTrue();
            empty.Value.TechnologySlugs.Count.ShouldBe(0);
        }

        [Fact]
        public void Revise_can_hide_a_position()
        {
            Result<LocalizedText> text = LocalizedText.Create("Firma", "Company");
            Result<Position> created = Position.Create(text.Value, Clock());
            Result revised = created.Value.Revise(LocalizedText.Create("Nowa", "New").Value, Clock(), true);

            created.Value.Hidden.ShouldBeTrue();
            created.Value.Text.Polish.ShouldBe("Nowa");
            revised.IsSuccess.ShouldBeTrue();
        }

        private static FakeTimeProvider Clock()
        {
            return new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 16, 0, 0, TimeSpan.Zero));
        }
    }
}