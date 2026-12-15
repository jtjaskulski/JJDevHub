using JJDevHub.Shared.Kernel;

namespace Cv.Domain
{
    public sealed class Project : AggregateRoot
    {
        private Project(Guid id)
            : base(id)
        {
            Text = LocalizedText.Empty;
            TechnologySlugs = [];
        }

        public LocalizedText Text { get; private set; }

        public IReadOnlyList<Slug> TechnologySlugs { get; private set; }

        public bool Hidden { get; private set; }

        public static Project Blank(Guid id)
        {
            return new Project(id);
        }

        public static Result<Project> Create(LocalizedText text, IReadOnlyList<Slug> technologySlugs, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return Result<Project>.Fail(ready.Error);
            }

            Result slugs = Unique(technologySlugs);
            if (!slugs.IsSuccess)
            {
                return Result<Project>.Fail(slugs.Error);
            }

            var project = new Project(Guid.CreateVersion7());
            project.Raise(new ProjectCreated(text, Copy(technologySlugs), clock.GetUtcNow(), hidden));
            return Result<Project>.Ok(project);
        }

        public Result Revise(LocalizedText text, IReadOnlyList<Slug> technologySlugs, TimeProvider clock, bool hidden = false)
        {
            Result ready = SectionRules.Require(text, clock);
            if (!ready.IsSuccess)
            {
                return ready;
            }

            Result slugs = Unique(technologySlugs);
            if (!slugs.IsSuccess)
            {
                return slugs;
            }

            Raise(new ProjectRevised(text, Copy(technologySlugs), clock.GetUtcNow(), hidden));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case ProjectCreated created:
                    Text = created.Text;
                    TechnologySlugs = created.TechnologySlugs;
                    Hidden = created.Hidden;
                    break;
                case ProjectRevised revised:
                    Text = revised.Text;
                    TechnologySlugs = revised.TechnologySlugs;
                    Hidden = revised.Hidden;
                    break;
                default:
                    throw new InvalidOperationException($"Project cannot apply {domainEvent.GetType().Name}.");
            }
        }

        private static Result Unique(IReadOnlyList<Slug> technologySlugs)
        {
            ArgumentNullException.ThrowIfNull(technologySlugs);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (Slug slug in technologySlugs)
            {
                if (string.IsNullOrWhiteSpace(slug.Value))
                {
                    return Result.Fail(ResultErrorKind.Invalid, "cv.slug.invalid");
                }

                if (!seen.Add(slug.Value))
                {
                    return Result.Fail(ResultErrorKind.Invalid, "cv.project.slug_duplicate");
                }
            }

            return Result.Ok();
        }

        private static Slug[] Copy(IReadOnlyList<Slug> technologySlugs)
        {
            var copy = new Slug[technologySlugs.Count];
            for (int index = 0; index < technologySlugs.Count; index++)
            {
                copy[index] = technologySlugs[index];
            }

            return copy;
        }
    }
}