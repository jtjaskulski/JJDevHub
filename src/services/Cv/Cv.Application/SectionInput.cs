using Cv.Application.UseCases.Commands;
using Cv.Domain;

using JJDevHub.Shared.Kernel;

namespace Cv.Application
{
    public static class SectionInput
    {
        public static Result<AggregateRoot> Create(CreateSectionCommand command, TimeProvider clock)
        {
            switch (command.Kind)
            {
                case SectionKinds.Profile:
                    return CreateProfile(command, clock);
                case SectionKinds.Position:
                    return CreatePosition(command, clock);
                case SectionKinds.Project:
                    return CreateProject(command, clock);
                case SectionKinds.Education:
                    return CreateEducation(command, clock);
                case SectionKinds.Activity:
                    return CreateActivity(command, clock);
                case SectionKinds.Language:
                    return CreateLanguage(command, clock);
                case SectionKinds.Skill:
                    return CreateSkill(command, clock);
                default:
                    return Result<AggregateRoot>.Fail(ResultErrorKind.Invalid, "cv.section.kind");
            }
        }

        public static Result Revise(AggregateRoot section, ReviseSectionCommand command, TimeProvider clock)
        {
            switch (section)
            {
                case Profile profile:
                    return ReviseProfile(profile, command, clock);
                case Position position:
                    return RevisePosition(position, command, clock);
                case Project project:
                    return ReviseProject(project, command, clock);
                case Education education:
                    return ReviseEducation(education, command, clock);
                case Activity activity:
                    return ReviseActivity(activity, command, clock);
                case Language language:
                    return ReviseLanguage(language, command, clock);
                case Skill skill:
                    return ReviseSkill(skill, command, clock);
                default:
                    return Result.Fail(ResultErrorKind.Invalid, "cv.section.kind");
            }
        }

        private static Result<AggregateRoot> CreateProfile(CreateSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> headline = LocalizedText.Create(command.HeadlinePl, command.HeadlineEn);
            if (!headline.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(headline.Error);
            }

            Result<Profile> created = Profile.Create(headline.Value, clock, command.Hidden);
            if (!created.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(created.Error);
            }

            return Result<AggregateRoot>.Ok(created.Value);
        }

        private static Result<AggregateRoot> CreatePosition(CreateSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(text.Error);
            }

            Result<Position> created = Position.Create(text.Value, clock, command.Hidden);
            if (!created.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(created.Error);
            }

            return Result<AggregateRoot>.Ok(created.Value);
        }

        private static Result<AggregateRoot> CreateEducation(CreateSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(text.Error);
            }

            Result<Education> created = Education.Create(text.Value, clock, command.Hidden);
            if (!created.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(created.Error);
            }

            return Result<AggregateRoot>.Ok(created.Value);
        }

        private static Result<AggregateRoot> CreateActivity(CreateSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(text.Error);
            }

            Result<Activity> created = Activity.Create(text.Value, clock, command.Hidden);
            if (!created.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(created.Error);
            }

            return Result<AggregateRoot>.Ok(created.Value);
        }

        private static Result<AggregateRoot> CreateLanguage(CreateSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(text.Error);
            }

            Result<Language> created = Language.Create(text.Value, clock, command.Hidden);
            if (!created.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(created.Error);
            }

            return Result<AggregateRoot>.Ok(created.Value);
        }

        private static Result<AggregateRoot> CreateProject(CreateSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(text.Error);
            }

            Result<Slug[]> slugs = Slugs(command.TechnologySlugs);
            if (!slugs.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(slugs.Error);
            }

            Result<Project> created = Project.Create(text.Value, slugs.Value, clock, command.Hidden);
            if (!created.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(created.Error);
            }

            return Result<AggregateRoot>.Ok(created.Value);
        }

        private static Result<AggregateRoot> CreateSkill(CreateSectionCommand command, TimeProvider clock)
        {
            Result<Slug> slug = Slug.Create(command.TechnologySlug);
            if (!slug.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(slug.Error);
            }

            Result<Level> level = Level.Create(command.Level);
            if (!level.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(level.Error);
            }

            Result<Skill> created = Skill.Create(slug.Value, level.Value, clock, command.Hidden);
            if (!created.IsSuccess)
            {
                return Result<AggregateRoot>.Fail(created.Error);
            }

            return Result<AggregateRoot>.Ok(created.Value);
        }

        private static Result ReviseProfile(Profile profile, ReviseSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> headline = LocalizedText.Create(command.HeadlinePl, command.HeadlineEn);
            if (!headline.IsSuccess)
            {
                return Result.Fail(headline.Error);
            }

            return profile.Revise(headline.Value, clock, command.Hidden);
        }

        private static Result RevisePosition(Position position, ReviseSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result.Fail(text.Error);
            }

            return position.Revise(text.Value, clock, command.Hidden);
        }

        private static Result ReviseEducation(Education education, ReviseSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result.Fail(text.Error);
            }

            return education.Revise(text.Value, clock, command.Hidden);
        }

        private static Result ReviseActivity(Activity activity, ReviseSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result.Fail(text.Error);
            }

            return activity.Revise(text.Value, clock, command.Hidden);
        }

        private static Result ReviseLanguage(Language language, ReviseSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result.Fail(text.Error);
            }

            return language.Revise(text.Value, clock, command.Hidden);
        }

        private static Result ReviseProject(Project project, ReviseSectionCommand command, TimeProvider clock)
        {
            Result<LocalizedText> text = LocalizedText.Create(command.TextPl, command.TextEn);
            if (!text.IsSuccess)
            {
                return Result.Fail(text.Error);
            }

            Result<Slug[]> slugs = Slugs(command.TechnologySlugs);
            if (!slugs.IsSuccess)
            {
                return Result.Fail(slugs.Error);
            }

            return project.Revise(text.Value, slugs.Value, clock, command.Hidden);
        }

        private static Result ReviseSkill(Skill skill, ReviseSectionCommand command, TimeProvider clock)
        {
            Result<Slug> slug = Slug.Create(command.TechnologySlug);
            if (!slug.IsSuccess)
            {
                return Result.Fail(slug.Error);
            }

            Result<Level> level = Level.Create(command.Level);
            if (!level.IsSuccess)
            {
                return Result.Fail(level.Error);
            }

            return skill.Revise(slug.Value, level.Value, clock, command.Hidden);
        }

        private static Result<Slug[]> Slugs(IReadOnlyList<string>? values)
        {
            if (values is null)
            {
                return Result<Slug[]>.Fail(ResultErrorKind.Invalid, "cv.project.slugs_missing");
            }

            var slugs = new Slug[values.Count];
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < values.Count; index++)
            {
                Result<Slug> slug = Slug.Create(values[index]);
                if (!slug.IsSuccess)
                {
                    return Result<Slug[]>.Fail(slug.Error);
                }

                if (!seen.Add(slug.Value.Value))
                {
                    return Result<Slug[]>.Fail(ResultErrorKind.Invalid, "cv.project.slug_duplicate");
                }

                slugs[index] = slug.Value;
            }

            return Result<Slug[]>.Ok(slugs);
        }
    }
}