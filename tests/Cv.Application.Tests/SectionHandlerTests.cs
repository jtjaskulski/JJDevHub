using Cv.Application.Ports;
using Cv.Application.UseCases.Commands;
using Cv.Application.UseCases.Handlers;
using Cv.Contracts;
using Cv.Domain;

using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Cv.Application.Tests
{
    public sealed class SectionHandlerTests
    {
        [Fact]
        public async Task Create_second_profile_returns_exists()
        {
            Harness harness = Harness.Open();
            CreateSectionCommand command = Profile("pierwszy");

            Result<SectionWrite> first = await harness.Create.HandleAsync(command, CancellationToken.None);
            Result<SectionWrite> second = await harness.Create.HandleAsync(Profile("drugi"), CancellationToken.None);

            first.IsSuccess.ShouldBeTrue();
            second.IsSuccess.ShouldBeFalse();
            second.Error.Code.ShouldBe("cv.profile.exists");
            harness.Store.Calls.Count(call => call == "Append").ShouldBe(1);
            harness.Store.Messages.Count.ShouldBe(1);
            (await harness.Store.FindProfileAsync(CancellationToken.None)).ShouldNotBeNull().Id.ShouldBe(first.Value.Id);
        }

        [Fact]
        public async Task Create_skill_enqueues_section_topic_and_rejects_markup()
        {
            Harness harness = Harness.Open();

            Result<SectionWrite> created = await harness.Create.HandleAsync(Skill("dotnet", "daily"), CancellationToken.None);
            Result<SectionWrite> markup = await harness.Create.HandleAsync(Skill("java", "<b>biegly</b>"), CancellationToken.None);

            created.IsSuccess.ShouldBeTrue();
            harness.Store.Messages.Count.ShouldBe(1);
            harness.Store.Messages[0].Topic.ShouldBe(KafkaTopics.Sections);
            harness.Store.Messages[0].Key.ShouldBe(created.Value.Id.ToString("D"));
            harness.Store.Messages[0].Type.ShouldBe(EventName.For<SkillCreatedV1>());
            markup.IsSuccess.ShouldBeFalse();
            markup.Error.Code.ShouldBe("cv.skill.level_invalid");
            harness.Store.Messages.Count.ShouldBe(1);
            harness.Store.Calls.Count(call => call == "Append").ShouldBe(1);
        }

        [Fact]
        public async Task Revise_frozen_slug_leaves_outbox_and_stream()
        {
            Harness harness = Harness.Open();
            Result<SectionWrite> created = await harness.Create.HandleAsync(Skill("dotnet", "daily"), CancellationToken.None);

            Result<SectionWrite> revised = await harness.Revise.HandleAsync(
                SkillRevise(created.Value.Id, 1, "java", "daily"),
                CancellationToken.None);
            IReadOnlyList<StreamEvent> history = await History(harness, SectionKinds.Skill, created.Value.Id);

            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Code.ShouldBe("cv.skill.slug_frozen");
            harness.Store.Messages.Count.ShouldBe(1);
            history.Count.ShouldBe(1);
            history[0].Type.ShouldBe("cv.skill-created.v1");
        }

        [Fact]
        public async Task Revise_with_stale_version_does_not_enqueue()
        {
            Harness harness = Harness.Open();
            Result<SectionWrite> created = await harness.Create.HandleAsync(Skill("dotnet", "daily"), CancellationToken.None);

            Result<SectionWrite> revised = await harness.Revise.HandleAsync(
                SkillRevise(created.Value.Id, 4, "dotnet", "expert"),
                CancellationToken.None);

            revised.IsSuccess.ShouldBeFalse();
            revised.Error.Code.ShouldBe("stream.version.conflict");
            harness.Store.Messages.Count.ShouldBe(1);
        }

        [Fact]
        public async Task Remove_skill_appends_event_and_does_not_delete_stream()
        {
            Harness harness = Harness.Open();
            Result<SectionWrite> created = await harness.Create.HandleAsync(Skill("dotnet", "daily"), CancellationToken.None);

            Result<SectionWrite> removed = await harness.Remove.HandleAsync(
                new RemoveSkillCommand(created.Value.Id, 1),
                CancellationToken.None);
            Result<SectionWrite> again = await harness.Remove.HandleAsync(
                new RemoveSkillCommand(created.Value.Id, 2),
                CancellationToken.None);
            IReadOnlyList<StreamEvent> history = await History(harness, SectionKinds.Skill, created.Value.Id);

            removed.IsSuccess.ShouldBeTrue();
            again.IsSuccess.ShouldBeFalse();
            again.Error.Code.ShouldBe("cv.skill.removed");
            history.Count.ShouldBe(2);
            history[0].Type.ShouldBe("cv.skill-created.v1");
            history[1].Type.ShouldBe("cv.skill-removed.v1");
            harness.Store.Calls.ShouldNotContain("Delete");
            harness.Store.Calls.ShouldContain("Append");
        }

        [Fact]
        public async Task Create_project_stores_slugs()
        {
            Harness harness = Harness.Open();
            var command = new CreateSectionCommand(
                SectionKinds.Project,
                null,
                null,
                "Hub",
                "Hub",
                ["dotnet", "kafka"],
                null,
                null);

            Result<SectionWrite> created = await harness.Create.HandleAsync(command, CancellationToken.None);
            IReadOnlyList<StreamEvent> history = await History(harness, SectionKinds.Project, created.Value.Id);
            Project project = Project.Blank(created.Value.Id);
            SectionEvents.Replay(project, history);

            created.IsSuccess.ShouldBeTrue();
            project.TechnologySlugs.Count.ShouldBe(2);
            project.TechnologySlugs[0].Value.ShouldBe("dotnet");
            project.TechnologySlugs[1].Value.ShouldBe("kafka");
        }

        [Fact]
        public void Contract_names_match_domain_facts()
        {
            Same<ProfileCreated, ProfileCreatedV1>();
            Same<ProfileRevised, ProfileRevisedV1>();
            Same<PositionCreated, PositionCreatedV1>();
            Same<PositionRevised, PositionRevisedV1>();
            Same<ProjectCreated, ProjectCreatedV1>();
            Same<ProjectRevised, ProjectRevisedV1>();
            Same<EducationCreated, EducationCreatedV1>();
            Same<EducationRevised, EducationRevisedV1>();
            Same<ActivityCreated, ActivityCreatedV1>();
            Same<ActivityRevised, ActivityRevisedV1>();
            Same<SkillCreated, SkillCreatedV1>();
            Same<SkillRevised, SkillRevisedV1>();
            Same<SkillRemoved, SkillRemovedV1>();
            Same<LanguageCreated, LanguageCreatedV1>();
            Same<LanguageRevised, LanguageRevisedV1>();
        }

        private static void Same<TDomain, TContract>()
        {
            EventName.For<TDomain>().ShouldBe(EventName.For<TContract>());
        }

        private static async Task<IReadOnlyList<StreamEvent>> History(Harness harness, string kind, Guid id)
        {
            Result<StreamKey> key = StreamKey.Create(SectionKinds.Stream(kind, id));
            Result<IReadOnlyList<StreamEvent>> history = await harness.Store.Read(key.Value, CancellationToken.None);
            history.IsSuccess.ShouldBeTrue();
            return history.Value;
        }

        private static CreateSectionCommand Profile(string headline)
        {
            return new CreateSectionCommand(SectionKinds.Profile, headline, headline, null, null, null, null, null);
        }

        private static CreateSectionCommand Skill(string slug, string level)
        {
            return new CreateSectionCommand(SectionKinds.Skill, null, null, null, null, null, slug, level);
        }

        private static ReviseSectionCommand SkillRevise(Guid id, int version, string slug, string level)
        {
            return new ReviseSectionCommand(SectionKinds.Skill, id, version, null, null, null, null, null, slug, level);
        }

        private sealed class Harness
        {
            private Harness(
                CreateSectionHandler create,
                ReviseSectionHandler revise,
                RemoveSkillHandler remove,
                MemorySectionStore store)
            {
                Create = create;
                Revise = revise;
                Remove = remove;
                Store = store;
            }

            public CreateSectionHandler Create { get; }

            public ReviseSectionHandler Revise { get; }

            public RemoveSkillHandler Remove { get; }

            public MemorySectionStore Store { get; }

            public static Harness Open()
            {
                var store = new MemorySectionStore();
                var recorder = new SectionRecorder(store, store, store, store, store, new FixedCorrelationId());
                var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 11, 16, 0, 0, TimeSpan.Zero));
                var actor = new OwnerActor();
                return new Harness(
                    new CreateSectionHandler(recorder, clock, actor),
                    new ReviseSectionHandler(recorder, clock, actor),
                    new RemoveSkillHandler(recorder, clock, actor),
                    store);
            }
        }

        private sealed class OwnerActor : ICurrentActor
        {
            public string Name => "owner";

            public bool IsOwner => true;

            public bool IsStudent => false;
        }
    }
}