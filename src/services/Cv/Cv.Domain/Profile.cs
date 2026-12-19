using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public sealed class Profile : AggregateRoot
    {
        private Profile(Guid id)
            : base(id)
        {
            Headline = LocalizedText.Empty;
        }

        public LocalizedText Headline { get; private set; }

        public bool Hidden { get; private set; }

        public static Profile Blank(Guid id)
        {
            return new Profile(id);
        }

        public static Result<Profile> Create(LocalizedText headline, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(headline, clock);
            if (!ready.IsSuccess)
            {
                return Result<Profile>.Fail(ready.Error);
            }

            var profile = new Profile(Guid.CreateVersion7());
            profile.Raise(new ProfileCreated(headline, clock.GetUtcNow(), hidden));
            return Result<Profile>.Ok(profile);
        }

        public Result Revise(LocalizedText headline, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(headline, clock);
            if (!ready.IsSuccess)
            {
                return ready;
            }

            Raise(new ProfileRevised(headline, clock.GetUtcNow(), hidden));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case ProfileCreated created:
                    Headline = created.Headline;
                    Hidden = created.Hidden;
                    break;
                case ProfileRevised revised:
                    Headline = revised.Headline;
                    Hidden = revised.Hidden;
                    break;
                default:
                    throw new InvalidOperationException($"Profile cannot apply {domainEvent.GetType().Name}.");
            }
        }
    }
}