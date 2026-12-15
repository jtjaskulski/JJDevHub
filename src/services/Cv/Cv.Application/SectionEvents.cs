using System.Globalization;
using System.Text;
using System.Text.Json;

using Cv.Contracts;
using Cv.Domain;

using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

namespace Cv.Application
{
    public static class SectionEvents
    {
        public static NewEvent ToStored(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case ProfileCreated created:
                    return Pack(new ProfileCreatedV1(Text(created.Headline.Polish), Text(created.Headline.English), created.OccurredAt, created.Hidden), created.OccurredAt);
                case ProfileRevised revised:
                    return Pack(new ProfileRevisedV1(Text(revised.Headline.Polish), Text(revised.Headline.English), revised.OccurredAt, revised.Hidden), revised.OccurredAt);
                case PositionCreated created:
                    return Pack(new PositionCreatedV1(Text(created.Text.Polish), Text(created.Text.English), created.OccurredAt, created.Hidden), created.OccurredAt);
                case PositionRevised revised:
                    return Pack(new PositionRevisedV1(Text(revised.Text.Polish), Text(revised.Text.English), revised.OccurredAt, revised.Hidden), revised.OccurredAt);
                case ProjectCreated created:
                    return Pack(new ProjectCreatedV1(Text(created.Text.Polish), Text(created.Text.English), Slugs(created.TechnologySlugs), created.OccurredAt, created.Hidden), created.OccurredAt);
                case ProjectRevised revised:
                    return Pack(new ProjectRevisedV1(Text(revised.Text.Polish), Text(revised.Text.English), Slugs(revised.TechnologySlugs), revised.OccurredAt, revised.Hidden), revised.OccurredAt);
                case EducationCreated created:
                    return Pack(new EducationCreatedV1(Text(created.Text.Polish), Text(created.Text.English), created.OccurredAt, created.Hidden), created.OccurredAt);
                case EducationRevised revised:
                    return Pack(new EducationRevisedV1(Text(revised.Text.Polish), Text(revised.Text.English), revised.OccurredAt, revised.Hidden), revised.OccurredAt);
                case ActivityCreated created:
                    return Pack(new ActivityCreatedV1(Text(created.Text.Polish), Text(created.Text.English), created.OccurredAt, created.Hidden), created.OccurredAt);
                case ActivityRevised revised:
                    return Pack(new ActivityRevisedV1(Text(revised.Text.Polish), Text(revised.Text.English), revised.OccurredAt, revised.Hidden), revised.OccurredAt);
                case LanguageCreated created:
                    return Pack(new LanguageCreatedV1(Text(created.Text.Polish), Text(created.Text.English), created.OccurredAt, created.Hidden), created.OccurredAt);
                case LanguageRevised revised:
                    return Pack(new LanguageRevisedV1(Text(revised.Text.Polish), Text(revised.Text.English), revised.OccurredAt, revised.Hidden), revised.OccurredAt);
                case SkillCreated created:
                    return Pack(new SkillCreatedV1(created.TechnologySlug.Value, created.Level.Value, created.OccurredAt, created.Hidden), created.OccurredAt);
                case SkillRevised revised:
                    return Pack(new SkillRevisedV1(revised.Level.Value, revised.OccurredAt, revised.Hidden), revised.OccurredAt);
                case SkillRemoved removed:
                    return Pack(new SkillRemovedV1(removed.OccurredAt), removed.OccurredAt);
                default:
                    throw new InvalidOperationException($"Section cannot store {domainEvent.GetType().Name}.");
            }
        }

        public static Result Replay(AggregateRoot section, IReadOnlyList<StreamEvent> history)
        {
            var events = new List<IDomainEvent>(history.Count);
            foreach (StreamEvent stored in history)
            {
                Result<IDomainEvent> domainEvent = ToDomain(stored);
                if (!domainEvent.IsSuccess)
                {
                    return Result.Fail(domainEvent.Error);
                }

                events.Add(domainEvent.Value);
            }

            section.Replay(events);
            return Result.Ok();
        }

        public static int SchemaVersion(string type)
        {
            int marker = type.LastIndexOf(".v", StringComparison.Ordinal);
            if (marker < 0 || marker + 2 >= type.Length)
            {
                throw new InvalidOperationException($"Type {type} has no schema version.");
            }

            string digits = type[(marker + 2)..];
            if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int version))
            {
                throw new InvalidOperationException($"Type {type} has no schema version.");
            }

            return version;
        }

        private static Result<IDomainEvent> ToDomain(StreamEvent stored)
        {
            string json = Encoding.UTF8.GetString(stored.Payload.Span);
            try
            {
                return Map(stored.Type, json);
            }
            catch (JsonException)
            {
                return Result<IDomainEvent>.Fail(ResultErrorKind.Invalid, "cv.event.invalid");
            }
            catch (InvalidOperationException)
            {
                return Result<IDomainEvent>.Fail(ResultErrorKind.Invalid, "cv.event.invalid");
            }
        }

        private static Result<IDomainEvent> Map(string type, string json)
        {
            if (type == EventName.For<ProfileCreatedV1>())
            {
                ProfileCreatedV1 created = ContractJson.Deserialize<ProfileCreatedV1>(json);
                return Result<IDomainEvent>.Ok(new ProfileCreated(LocalizedText.Restore(created.HeadlinePl, created.HeadlineEn), created.OccurredAt, created.Hidden));
            }

            if (type == EventName.For<ProfileRevisedV1>())
            {
                ProfileRevisedV1 revised = ContractJson.Deserialize<ProfileRevisedV1>(json);
                return Result<IDomainEvent>.Ok(new ProfileRevised(LocalizedText.Restore(revised.HeadlinePl, revised.HeadlineEn), revised.OccurredAt, revised.Hidden));
            }

            if (type == EventName.For<PositionCreatedV1>())
            {
                return TextCreated(ContractJson.Deserialize<PositionCreatedV1>(json));
            }

            if (type == EventName.For<PositionRevisedV1>())
            {
                return TextRevised(ContractJson.Deserialize<PositionRevisedV1>(json));
            }

            if (type == EventName.For<ProjectCreatedV1>())
            {
                return ProjectCreatedOf(ContractJson.Deserialize<ProjectCreatedV1>(json));
            }

            if (type == EventName.For<ProjectRevisedV1>())
            {
                return ProjectRevisedOf(ContractJson.Deserialize<ProjectRevisedV1>(json));
            }

            if (type == EventName.For<EducationCreatedV1>())
            {
                return EducationCreatedOf(ContractJson.Deserialize<EducationCreatedV1>(json));
            }

            if (type == EventName.For<EducationRevisedV1>())
            {
                return EducationRevisedOf(ContractJson.Deserialize<EducationRevisedV1>(json));
            }

            if (type == EventName.For<ActivityCreatedV1>())
            {
                return ActivityCreatedOf(ContractJson.Deserialize<ActivityCreatedV1>(json));
            }

            if (type == EventName.For<ActivityRevisedV1>())
            {
                return ActivityRevisedOf(ContractJson.Deserialize<ActivityRevisedV1>(json));
            }

            if (type == EventName.For<LanguageCreatedV1>())
            {
                return LanguageCreatedOf(ContractJson.Deserialize<LanguageCreatedV1>(json));
            }

            if (type == EventName.For<LanguageRevisedV1>())
            {
                return LanguageRevisedOf(ContractJson.Deserialize<LanguageRevisedV1>(json));
            }

            if (type == EventName.For<SkillCreatedV1>())
            {
                return SkillCreatedOf(ContractJson.Deserialize<SkillCreatedV1>(json));
            }

            if (type == EventName.For<SkillRevisedV1>())
            {
                return SkillRevisedOf(ContractJson.Deserialize<SkillRevisedV1>(json));
            }

            if (type == EventName.For<SkillRemovedV1>())
            {
                SkillRemovedV1 removed = ContractJson.Deserialize<SkillRemovedV1>(json);
                return Result<IDomainEvent>.Ok(new SkillRemoved(removed.OccurredAt));
            }

            return Result<IDomainEvent>.Fail(ResultErrorKind.Invalid, "cv.event.unknown");
        }

        private static Result<IDomainEvent> TextCreated(PositionCreatedV1 created)
        {
            return Result<IDomainEvent>.Ok(new PositionCreated(LocalizedText.Restore(created.TextPl, created.TextEn), created.OccurredAt, created.Hidden));
        }

        private static Result<IDomainEvent> TextRevised(PositionRevisedV1 revised)
        {
            return Result<IDomainEvent>.Ok(new PositionRevised(LocalizedText.Restore(revised.TextPl, revised.TextEn), revised.OccurredAt, revised.Hidden));
        }

        private static Result<IDomainEvent> EducationCreatedOf(EducationCreatedV1 created)
        {
            return Result<IDomainEvent>.Ok(new EducationCreated(LocalizedText.Restore(created.TextPl, created.TextEn), created.OccurredAt, created.Hidden));
        }

        private static Result<IDomainEvent> EducationRevisedOf(EducationRevisedV1 revised)
        {
            return Result<IDomainEvent>.Ok(new EducationRevised(LocalizedText.Restore(revised.TextPl, revised.TextEn), revised.OccurredAt, revised.Hidden));
        }

        private static Result<IDomainEvent> ActivityCreatedOf(ActivityCreatedV1 created)
        {
            return Result<IDomainEvent>.Ok(new ActivityCreated(LocalizedText.Restore(created.TextPl, created.TextEn), created.OccurredAt, created.Hidden));
        }

        private static Result<IDomainEvent> ActivityRevisedOf(ActivityRevisedV1 revised)
        {
            return Result<IDomainEvent>.Ok(new ActivityRevised(LocalizedText.Restore(revised.TextPl, revised.TextEn), revised.OccurredAt, revised.Hidden));
        }

        private static Result<IDomainEvent> LanguageCreatedOf(LanguageCreatedV1 created)
        {
            return Result<IDomainEvent>.Ok(new LanguageCreated(LocalizedText.Restore(created.TextPl, created.TextEn), created.OccurredAt, created.Hidden));
        }

        private static Result<IDomainEvent> LanguageRevisedOf(LanguageRevisedV1 revised)
        {
            return Result<IDomainEvent>.Ok(new LanguageRevised(LocalizedText.Restore(revised.TextPl, revised.TextEn), revised.OccurredAt, revised.Hidden));
        }

        private static Result<IDomainEvent> ProjectCreatedOf(ProjectCreatedV1 created)
        {
            Result<Slug[]> slugs = ParseSlugs(created.TechnologySlugs);
            if (!slugs.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(slugs.Error);
            }

            return Result<IDomainEvent>.Ok(new ProjectCreated(LocalizedText.Restore(created.TextPl, created.TextEn), slugs.Value, created.OccurredAt, created.Hidden));
        }

        private static Result<IDomainEvent> ProjectRevisedOf(ProjectRevisedV1 revised)
        {
            Result<Slug[]> slugs = ParseSlugs(revised.TechnologySlugs);
            if (!slugs.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(slugs.Error);
            }

            return Result<IDomainEvent>.Ok(new ProjectRevised(LocalizedText.Restore(revised.TextPl, revised.TextEn), slugs.Value, revised.OccurredAt, revised.Hidden));
        }

        private static Result<IDomainEvent> SkillCreatedOf(SkillCreatedV1 created)
        {
            Result<Slug> slug = Slug.Create(created.TechnologySlug);
            if (!slug.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(slug.Error);
            }

            Result<Level> level = Level.Create(created.Level);
            if (!level.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(level.Error);
            }

            return Result<IDomainEvent>.Ok(new SkillCreated(slug.Value, level.Value, created.OccurredAt, created.Hidden));
        }

        private static Result<IDomainEvent> SkillRevisedOf(SkillRevisedV1 revised)
        {
            Result<Level> level = Level.Create(revised.Level);
            if (!level.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(level.Error);
            }

            return Result<IDomainEvent>.Ok(new SkillRevised(level.Value, revised.OccurredAt, revised.Hidden));
        }

        private static Result<Slug[]> ParseSlugs(string[]? values)
        {
            if (values is null)
            {
                return Result<Slug[]>.Fail(ResultErrorKind.Invalid, "cv.project.slugs_missing");
            }

            var slugs = new Slug[values.Length];
            for (int index = 0; index < values.Length; index++)
            {
                Result<Slug> slug = Slug.Create(values[index]);
                if (!slug.IsSuccess)
                {
                    return Result<Slug[]>.Fail(slug.Error);
                }

                slugs[index] = slug.Value;
            }

            return Result<Slug[]>.Ok(slugs);
        }

        private static NewEvent Pack<T>(T contract, DateTimeOffset occurredAt)
            where T : class
        {
            string json = ContractJson.Serialize(contract);
            return new NewEvent(EventName.For<T>(), Encoding.UTF8.GetBytes(json), occurredAt);
        }

        private static string Text(string? value)
        {
            if (value is null)
            {
                return "";
            }

            return value;
        }

        private static string[] Slugs(IReadOnlyList<Slug> slugs)
        {
            var values = new string[slugs.Count];
            for (int index = 0; index < slugs.Count; index++)
            {
                values[index] = slugs[index].Value;
            }

            return values;
        }
    }
}