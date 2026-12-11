using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public sealed class Language : AggregateRoot
    {
        private Language(Guid id)
            : base(id)
        {
            Text = LocalizedText.Empty;
        }

        public LocalizedText Text { get; private set; }

        public static Language Blank(Guid id)
        {
            return new Language(id);
        }

        public static Result<Language> Create(LocalizedText text, TimeProvider clock)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return Result<Language>.Fail(ready.Error);
            }

            var section = new Language(Guid.CreateVersion7());
            section.Raise(new LanguageCreated(text, clock.GetUtcNow()));
            return Result<Language>.Ok(section);
        }

        public Result Revise(LocalizedText text, TimeProvider clock)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return ready;
            }

            Raise(new LanguageRevised(text, clock.GetUtcNow()));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case LanguageCreated created:
                    Text = created.Text;
                    break;
                case LanguageRevised revised:
                    Text = revised.Text;
                    break;
                default:
                    throw new InvalidOperationException($"Language cannot apply {domainEvent.GetType().Name}.");
            }
        }
    }
}