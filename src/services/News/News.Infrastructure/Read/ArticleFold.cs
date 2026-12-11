using System.Text.Json;

using JJDevHub.Shared.Kernel;

using News.Contracts;

namespace News.Infrastructure.Read
{
    public static class ArticleFold
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        public static string Serialize(ArticleState state)
        {
            return JsonSerializer.Serialize(state, Json);
        }

        public static Result<ArticleState> Apply(
            ArticleState? current,
            string key,
            string type,
            string json,
            int streamVersion)
        {
            if (streamVersion < 1 || string.IsNullOrWhiteSpace(key))
            {
                return Result<ArticleState>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
            }

            try
            {
                return Map(current, key, type, json, streamVersion);
            }
            catch (JsonException)
            {
                return Result<ArticleState>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
            }
            catch (InvalidOperationException)
            {
                return Result<ArticleState>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
            }
        }

        private static Result<ArticleState> Map(
            ArticleState? current,
            string key,
            string type,
            string json,
            int streamVersion)
        {
            if (type == EventName.For<ArticleCreatedV1>())
            {
                ArticleCreatedV1 created = ContractJson.Deserialize<ArticleCreatedV1>(json);
                if (created.Slug != key)
                {
                    return Result<ArticleState>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
                }

                return Result<ArticleState>.Ok(new ArticleState(
                    created.Slug,
                    created.TitlePl,
                    created.TitleEn,
                    created.BodyPl,
                    created.BodyEn,
                    created.Visibility,
                    false,
                    null,
                    created.OccurredAt,
                    streamVersion));
            }

            if (type == EventName.For<ArticleRevisedV1>())
            {
                return Revise(current, key, ContractJson.Deserialize<ArticleRevisedV1>(json), streamVersion);
            }

            if (type == EventName.For<ArticlePublishedV1>())
            {
                return Publish(current, key, ContractJson.Deserialize<ArticlePublishedV1>(json), streamVersion);
            }

            return Result<ArticleState>.Fail(ResultErrorKind.Invalid, "news.event.unknown");
        }

        private static Result<ArticleState> Revise(
            ArticleState? current,
            string key,
            ArticleRevisedV1 revised,
            int streamVersion)
        {
            if (current is null || revised.Slug != key || current.Slug != key)
            {
                return Result<ArticleState>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
            }

            return Result<ArticleState>.Ok(current with
            {
                TitlePl = revised.TitlePl,
                TitleEn = revised.TitleEn,
                BodyPl = revised.BodyPl,
                BodyEn = revised.BodyEn,
                Visibility = revised.Visibility,
                OccurredAt = revised.OccurredAt,
                Version = streamVersion,
            });
        }

        private static Result<ArticleState> Publish(
            ArticleState? current,
            string key,
            ArticlePublishedV1 published,
            int streamVersion)
        {
            if (current is null || published.Slug != key || current.Slug != key)
            {
                return Result<ArticleState>.Fail(ResultErrorKind.Invalid, "news.event.invalid");
            }

            return Result<ArticleState>.Ok(current with
            {
                IsPublished = true,
                PublishedAt = published.OccurredAt,
                OccurredAt = published.OccurredAt,
                Version = streamVersion,
            });
        }
    }
}