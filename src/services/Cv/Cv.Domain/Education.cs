using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public sealed class Education : AggregateRoot
    {
        private Education(Guid id)
            : base(id)
        {
            Text = LocalizedText.Empty;
        }

        public LocalizedText Text { get; private set; }

        public bool Hidden { get; private set; }

        public static Education Blank(Guid id)
        {
            return new Education(id);
        }

        public static Result<Education> Create(LocalizedText text, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return Result<Education>.Fail(ready.Error);
            }

            var section = new Education(Guid.CreateVersion7());
            section.Raise(new EducationCreated(text, clock.GetUtcNow(), hidden));
            return Result<Education>.Ok(section);
        }

        public Result Revise(LocalizedText text, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return ready;
            }

            Raise(new EducationRevised(text, clock.GetUtcNow(), hidden));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case EducationCreated created:
                    Text = created.Text;
                    Hidden = created.Hidden;
                    break;
                case EducationRevised revised:
                    Text = revised.Text;
                    Hidden = revised.Hidden;
                    break;
                default:
                    throw new InvalidOperationException($"Education cannot apply {domainEvent.GetType().Name}.");
            }
        }
    }
}