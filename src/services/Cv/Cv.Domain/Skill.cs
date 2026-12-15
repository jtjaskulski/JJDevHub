using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public sealed class Skill : AggregateRoot
    {
        private Skill(Guid id)
            : base(id)
        {
        }

        public Slug TechnologySlug { get; private set; }

        public Level Level { get; private set; }

        public bool IsRemoved { get; private set; }

        public bool Hidden { get; private set; }

        public static Skill Blank(Guid id)
        {
            return new Skill(id);
        }

        public static Result<Skill> Create(Slug technologySlug, Level level, TimeProvider clock, bool hidden = false)
        {
            Result clockReady = SectionRules.RequireClock(clock);
            if (!clockReady.IsSuccess)
            {
                return Result<Skill>.Fail(clockReady.Error);
            }

            Result identity = Identity(technologySlug, level);
            if (!identity.IsSuccess)
            {
                return Result<Skill>.Fail(identity.Error);
            }

            var skill = new Skill(Guid.CreateVersion7());
            skill.Raise(new SkillCreated(technologySlug, level, clock.GetUtcNow(), hidden));
            return Result<Skill>.Ok(skill);
        }

        public Result Revise(Slug technologySlug, Level level, TimeProvider clock, bool hidden = false)
        {
            Result clockReady = SectionRules.RequireClock(clock);
            if (!clockReady.IsSuccess)
            {
                return clockReady;
            }

            if (IsRemoved)
            {
                return Result.Fail(ResultErrorKind.Invalid, "cv.skill.removed");
            }

            if (technologySlug != TechnologySlug)
            {
                return Result.Fail(ResultErrorKind.Invalid, "cv.skill.slug_frozen");
            }

            Result identity = Identity(technologySlug, level);
            if (!identity.IsSuccess)
            {
                return identity;
            }

            Raise(new SkillRevised(level, clock.GetUtcNow(), hidden));
            return Result.Ok();
        }

        public Result Remove(TimeProvider clock)
        {
            Result clockReady = SectionRules.RequireClock(clock);
            if (!clockReady.IsSuccess)
            {
                return clockReady;
            }

            if (IsRemoved)
            {
                return Result.Fail(ResultErrorKind.Invalid, "cv.skill.removed");
            }

            Raise(new SkillRemoved(clock.GetUtcNow()));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case SkillCreated created:
                    TechnologySlug = created.TechnologySlug;
                    Level = created.Level;
                    Hidden = created.Hidden;
                    break;
                case SkillRevised revised:
                    Level = revised.Level;
                    Hidden = revised.Hidden;
                    break;
                case SkillRemoved:
                    IsRemoved = true;
                    break;
                default:
                    throw new InvalidOperationException($"Skill cannot apply {domainEvent.GetType().Name}.");
            }
        }

        private static Result Identity(Slug technologySlug, Level level)
        {
            if (string.IsNullOrWhiteSpace(technologySlug.Value))
            {
                return Result.Fail(ResultErrorKind.Invalid, "cv.slug.invalid");
            }

            if (string.IsNullOrWhiteSpace(level.Value))
            {
                return Result.Fail(ResultErrorKind.Invalid, "cv.skill.level_invalid");
            }

            return Result.Ok();
        }
    }
}