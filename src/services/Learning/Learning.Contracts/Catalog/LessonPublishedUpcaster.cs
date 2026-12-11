using Learning.Contracts;

namespace Learning.Contracts.Catalog
{
    public static class LessonPublishedUpcaster
    {
        public static LessonPublishedV2 ToV2(string json, int schemaVersion)
        {
            if (schemaVersion == 1)
            {
                return FromV1(json);
            }

            if (schemaVersion == 2)
            {
                return ContractJson.Deserialize<LessonPublishedV2>(json);
            }

            throw new UnknownSchemaException(schemaVersion);
        }

        private static LessonPublishedV2 FromV1(string json)
        {
            LessonPublishedV1 source = ContractJson.Deserialize<LessonPublishedV1>(json);
            return new LessonPublishedV2(
                source.Slug,
                source.CourseSlug,
                source.TitlePl,
                source.TitleEn,
                source.Visibility,
                source.Order,
                source.OccurredAt,
                null);
        }
    }
}