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

        public static Activity Blank(Guid id)
        {
            return new Activity(id);
        }

        public static Result<Activity> Create(LocalizedText text, TimeProvider clock)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return Result<Activity>.Fail(ready.Error);
            }

            var section = new Activity(Guid.CreateVersion7());
            section.Raise(new ActivityCreated(text, clock.GetUtcNow()));
            return Result<Activity>.Ok(section);
        }

        public Result Revise(LocalizedText text, TimeProvider clock)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return ready;
            }

            Raise(new ActivityRevised(text, clock.GetUtcNow()));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case ActivityCreated created:
                    Text = created.Text;
                    break;
                case ActivityRevised revised:
                    Text = revised.Text;
                    break;
                default:
                    throw new InvalidOperationException($"Activity cannot apply {domainEvent.GetType().Name}.");
            }
        }
    }
}