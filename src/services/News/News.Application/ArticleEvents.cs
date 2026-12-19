using System.Text;
using System.Text.Json;

using JJDevHub.EventStore;
using JJDevHub.Shared.Kernel;

using News.Contracts;
using News.Domain;

namespace News.Application
{
    public static class ArticleEvents
    {
        public static NewEvent ToStored(IDomainEvent domainEvent, string slug)
        {
            switch (domainEvent)
            {
                case ArticleCreated created:
                    return Pack(
                        new ArticleCreatedV1(
                            created.Slug.Value,
                            Text(created.Title.Polish),
                            Text(created.Title.English),
                            Text(created.Body.Polish),
                            Text(created.Body.English),
                            VisibilityText.Format(created.Visibility),
                            created.OccurredAt),
                        created.OccurredAt);
                case ArticleRevised revised:
                    return Pack(
                        new ArticleRevisedV1(
                            slug,
                            Text(revised.Title.Polish),
                            Text(revised.Title.English),
                            Text(revised.Body.Polish),
                            Text(revised.Body.English),
                            VisibilityText.Format(revised.Visibility),
                            revised.OccurredAt),
                        revised.OccurredAt);
                case ArticlePublished published:
                    return Pack(new ArticlePublishedV1(slug, published.OccurredAt), published.OccurredAt);
                default:
                    throw new InvalidOperationException($"Article cannot store {domainEvent.GetType().Name}.");
            }
        }

        public static Result Replay(Article article, IReadOnlyList<StreamEvent> history)
        {
            var events = new List<IDomainEvent>(history.Count);
            foreach (StreamEvent stored in history)
            {
                Result<IDomainEvent> domainEvent = ToDomain(stored);
                if (!domainEvent.IsSuccess)
                {
                    return Result.Fail(domainEvent.Error);
                }

                events.Add(domainEvent.Value);
            }

            article.Replay(events);
            return Result.Ok();
        }

        public static Result<IDomainEvent> ToDomain(StreamEvent stored)
        {
            string json = Encoding.UTF8.GetString(stored.Payload.Span);
            try
            {
                return Map(stored.Type, json);
            }
            catch (JsonException)
            {
                return Result<IDomainEvent>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
            }
            catch (InvalidOperationException)
            {
                return Result<IDomainEvent>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
            }
        }

        private static Result<IDomainEvent> Map(string type, string json)
        {
            if (type == EventName.For<ArticleCreatedV1>())
            {
                return Created(ContractJson.Deserialize<ArticleCreatedV1>(json));
            }

            if (type == EventName.For<ArticleRevisedV1>())
            {
                return Revised(ContractJson.Deserialize<ArticleRevisedV1>(json));
            }

            if (type == EventName.For<ArticlePublishedV1>())
            {
                ArticlePublishedV1 published = ContractJson.Deserialize<ArticlePublishedV1>(json);
                return Result<IDomainEvent>.Ok(new ArticlePublished(published.OccurredAt));
            }

            return Result<IDomainEvent>.Fail(ResultErrorKind.Invalid, "news.event.unknown");
        }

        private static Result<IDomainEvent> Created(ArticleCreatedV1 created)
        {
            Result<Slug> slug = Slug.Create(created.Slug);
            if (!slug.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(slug.Error);
            }

            Result<Visibility> visibility = VisibilityText.Parse(created.Visibility);
            if (!visibility.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(visibility.Error);
            }

            return Result<IDomainEvent>.Ok(new ArticleCreated(
                slug.Value,
                LocalizedText.Restore(created.TitlePl, created.TitleEn),
                LocalizedText.Restore(created.BodyPl, created.BodyEn),
                visibility.Value,
                created.OccurredAt));
        }

        private static Result<IDomainEvent> Revised(ArticleRevisedV1 revised)
        {
            Result<Visibility> visibility = VisibilityText.Parse(revised.Visibility);
            if (!visibility.IsSuccess)
            {
                return Result<IDomainEvent>.Fail(visibility.Error);
            }

            return Result<IDomainEvent>.Ok(new ArticleRevised(
                LocalizedText.Restore(revised.TitlePl, revised.TitleEn),
                LocalizedText.Restore(revised.BodyPl, revised.BodyEn),
                visibility.Value,
                revised.OccurredAt));
        }

        private static NewEvent Pack<T>(T contract, DateTimeOffset occurredAt)
            where T : class
        {
            string json = ContractJson.Serialize(contract);
            return new NewEvent(EventName.For<T>(), Encoding.UTF8.GetBytes(json), occurredAt);
        }

        private static string Text(string? value)
        {
            if (value is null)
            {
                return "";
            }

            return value;
        }
    }
}