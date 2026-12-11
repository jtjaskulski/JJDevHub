using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public sealed class Position : AggregateRoot
    {
        private Position(Guid id)
            : base(id)
        {
            Text = LocalizedText.Empty;
        }

        public LocalizedText Text { get; private set; }

        public static Position Blank(Guid id)
        {
            return new Position(id);
        }

        public static Result<Position> Create(LocalizedText text, TimeProvider clock)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return Result<Position>.Fail(ready.Error);
            }

            var position = new Position(Guid.CreateVersion7());
            position.Raise(new PositionCreated(text, clock.GetUtcNow()));
            return Result<Position>.Ok(position);
        }

        public Result Revise(LocalizedText text, TimeProvider clock)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return ready;
            }

            Raise(new PositionRevised(text, clock.GetUtcNow()));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case PositionCreated created:
                    Text = created.Text;
                    break;
                case PositionRevised revised:
                    Text = revised.Text;
                    break;
                default:
                    throw new InvalidOperationException($"Position cannot apply {domainEvent.GetType().Name}.");
            }
        }
    }
}