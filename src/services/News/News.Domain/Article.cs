using JJDevHub.Shared.Kernel;

namespace News.Domain
{
    public sealed class Article : AggregateRoot
    {
        private Article(Guid id)
            : base(id)
        {
            Title = LocalizedText.Empty;
            Body = LocalizedText.Empty;
        }

        public Slug Slug { get; private set; }

        public LocalizedText Title { get; private set; }

        public LocalizedText Body { get; private set; }

        public Visibility Visibility { get; private set; }

        public bool IsPublished { get; private set; }

        public DateTimeOffset? PublishedAt { get; private set; }

        public static Article Blank(Guid id)
        {
            return new Article(id);
        }

        public static Result<Article> Create(
            Slug slug,
            LocalizedText title,
            LocalizedText body,
            Visibility visibility,
            TimeProvider clock)
        {
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(body);
            ArgumentNullException.ThrowIfNull(clock);
            if (title.IsBlank)
            {
                return Result<Article>.Fail(ResultErrorKind.Invalid, "news.title.blank");
            }

            var article = new Article(Guid.CreateVersion7());
            article.Raise(new ArticleCreated(slug, title, body, visibility, clock.GetUtcNow()));
            return Result<Article>.Ok(article);
        }

        public Result Revise(LocalizedText title, LocalizedText body, Visibility visibility, TimeProvider clock)
        {
            ArgumentNullException.ThrowIfNull(title);
            ArgumentNullException.ThrowIfNull(body);
            ArgumentNullException.ThrowIfNull(clock);
            if (title.IsBlank)
            {
                return Result.Fail(ResultErrorKind.Invalid, "news.title.blank");
            }

            Raise(new ArticleRevised(title, body, visibility, clock.GetUtcNow()));
            return Result.Ok();
        }

        public Result Publish(TimeProvider clock)
        {
            ArgumentNullException.ThrowIfNull(clock);
            if (IsPublished)
            {
                return Result.Ok();
            }

            Raise(new ArticlePublished(clock.GetUtcNow()));
            return Result.Ok();
        }

        protected override void Apply(IDomainEvent domainEvent)
        {
            switch (domainEvent)
            {
                case ArticleCreated created:
                    Slug = created.Slug;
                    Title = created.Title;
                    Body = created.Body;
                    Visibility = created.Visibility;
                    break;
                case ArticleRevised revised:
                    Title = revised.Title;
                    Body = revised.Body;
                    Visibility = revised.Visibility;
                    break;
                case ArticlePublished published:
                    IsPublished = true;
                    PublishedAt = published.OccurredAt;
                    break;
                default:
                    throw new InvalidOperationException($"Article cannot apply {domainEvent.GetType().Name}.");
            }
        }
    }
}