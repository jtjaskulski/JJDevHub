using System.Globalization;
using System.Text;

using JJDevHub.Audit;
using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

using News.Application.Ports;
using News.Contracts;
using News.Domain;

namespace News.Application
{
    public sealed class ArticleRecorder(
        IArticleIndex index,
        IEventStore store,
        IOutbox outbox,
        IUnitOfWork unitOfWork,
        IAuditLog audit,
        ICorrelationId correlationId)
    {
        public async Task<Result<Article>> LoadAsync(string slug, CancellationToken cancellationToken)
        {
            ArticlePointer? pointer = await index.FindAsync(slug, cancellationToken);
            if (pointer is null)
            {
                return Result<Article>.Fail(ResultErrorKind.NotFound, "news.article.missing");
            }

            Result<StreamKey> key = StreamKey.Create(pointer.StreamId);
            if (!key.IsSuccess)
            {
                return Result<Article>.Fail(key.Error);
            }

            Result<IReadOnlyList<StreamEvent>> history = await store.Read(key.Value, cancellationToken);
            if (!history.IsSuccess)
            {
                return Result<Article>.Fail(history.Error);
            }

            Article article = Article.Blank(pointer.ArticleId);
            Result replayed = ArticleEvents.Replay(article, history.Value);
            if (!replayed.IsSuccess)
            {
                return Result<Article>.Fail(replayed.Error);
            }

            return Result<Article>.Ok(article);
        }

        public Task<Result> InsertAsync(Article article, CancellationToken cancellationToken)
        {
            return index.InsertAsync(
                new ArticlePointer(article.Slug.Value, article.Id, ArticleStreams.Format(article.Id)),
                cancellationToken);
        }

        public async Task<Result<int>> CommitAsync(
            Article article,
            string actor,
            string action,
            string? before,
            CancellationToken cancellationToken)
        {
            if (article.UncommittedEvents.Count == 0)
            {
                return Result<int>.Ok(article.Version);
            }

            int expected = article.Version - article.UncommittedEvents.Count;
            var events = new List<NewEvent>(article.UncommittedEvents.Count);
            foreach (IDomainEvent domainEvent in article.UncommittedEvents)
            {
                events.Add(ArticleEvents.ToStored(domainEvent, article.Slug.Value));
            }

            Result<StreamKey> key = StreamKey.Create(ArticleStreams.Format(article.Id));
            if (!key.IsSuccess)
            {
                return Result<int>.Fail(key.Error);
            }

            Result appended = await store.Append(key.Value, expected, events, cancellationToken);
            if (!appended.IsSuccess)
            {
                return Result<int>.Fail(appended.Error);
            }

            await EnqueueAsync(article.Slug.Value, events, expected, cancellationToken);
            NewEvent last = events[^1];
            await audit.AppendAsync(
                new AuditDraft(
                    last.OccurredAt,
                    actor,
                    action,
                    ArticleDocuments.Type,
                    article.Id,
                    before,
                    ArticleDocuments.Describe(article),
                    correlationId.Current),
                cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<int>.Ok(article.Version);
        }

        private async Task EnqueueAsync(
            string slug,
            IReadOnlyList<NewEvent> events,
            int expected,
            CancellationToken cancellationToken)
        {
            for (int index = 0; index < events.Count; index++)
            {
                NewEvent item = events[index];
                await outbox.EnqueueAsync(
                    new OutboxMessage(
                        Guid.CreateVersion7(),
                        KafkaTopics.Articles,
                        slug,
                        item.Type,
                        SchemaVersion(item.Type),
                        Encoding.UTF8.GetString(item.Payload.Span),
                        correlationId.Current,
                        expected + index + 1,
                        item.OccurredAt),
                    cancellationToken);
            }
        }

        private static int SchemaVersion(string type)
        {
            int marker = type.LastIndexOf(".v", StringComparison.Ordinal);
            if (marker < 0 || marker + 2 >= type.Length)
            {
                throw new InvalidOperationException($"Type {type} has no schema version.");
            }

            string digits = type[(marker + 2)..];
            if (!int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int version))
            {
                throw new InvalidOperationException($"Type {type} has no schema version.");
            }

            return version;
        }
    }
}