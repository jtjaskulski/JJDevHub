using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public sealed class Activity : AggregateRoot
    {
        private Activity(Guid id)
            : base(id)
        {
            Text = LocalizedText.Empty;
        }

        public LocalizedText Text { get; private set; }

        public bool Hidden { get; private set; }

        public static Activity Blank(Guid id)
        {
            return new Activity(id);
        }

        public static Result<Activity> Create(LocalizedText text, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return Result<Activity>.Fail(ready.Error);
            }

            var section = new Activity(Guid.CreateVersion7());
            section.Raise(new ActivityCreated(text, clock.GetUtcNow(), hidden));
            return Result<Activity>.Ok(section);
        }

        public Result Revise(LocalizedText text, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return ready;
            }

            Raise(new ActivityRevised(text, clock.GetUtcNow(), hidden));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case ActivityCreated created:
                    Text = created.Text;
                    Hidden = created.Hidden;
                    break;
                case ActivityRevised revised:
                    Text = revised.Text;
                    Hidden = revised.Hidden;
                    break;
                default:
                    throw new InvalidOperationException($"Activity cannot apply {domainEvent.GetType().Name}.");
            }
        }
    }
}