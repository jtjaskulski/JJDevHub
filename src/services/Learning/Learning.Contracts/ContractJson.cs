using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Learning.Contracts.Catalog;
using Learning.Contracts.Enrollment;
using Learning.Contracts.Integration;

namespace Learning.Contracts
{
    public static class ContractJson
    {
        public static string Serialize<T>(T value)
        {
            JsonTypeInfo<T> info = Info<T>();
            return JsonSerializer.Serialize(value, info);
        }

        public static string Serialize(object? value)
        {
            if (value is null)
            {
                throw new InvalidOperationException("Type payload is not in ContractJsonContext.");
            }

            JsonTypeInfo? info = Resolve(value.GetType());
            if (info is null)
            {
                throw new InvalidOperationException($"Type {value.GetType().Name} is not in ContractJsonContext.");
            }

            return JsonSerializer.Serialize(value, info);
        }

        public static T Deserialize<T>(string json)
            where T : class
        {
            JsonTypeInfo<T> info = Info<T>();
            T? value = JsonSerializer.Deserialize(json, info);
            if (value is null)
            {
                throw new InvalidOperationException($"Type {typeof(T).Name} did not deserialize.");
            }

            return value;
        }

        private static JsonTypeInfo<T> Info<T>()
        {
            JsonTypeInfo? info = Resolve(typeof(T));
            if (info is JsonTypeInfo<T> typed)
            {
                return typed;
            }

            throw new InvalidOperationException($"Type {typeof(T).Name} is not in ContractJsonContext.");
        }

        private static JsonTypeInfo? Resolve(Type type)
        {
            if (type == typeof(TechnologyPublishedV1))
            {
                return ContractJsonContext.Default.TechnologyPublishedV1;
            }

            if (type == typeof(CoursePublishedV1))
            {
                return ContractJsonContext.Default.CoursePublishedV1;
            }

            if (type == typeof(LessonPublishedV1))
            {
                return ContractJsonContext.Default.LessonPublishedV1;
            }

            if (type == typeof(LessonPublishedV2))
            {
                return ContractJsonContext.Default.LessonPublishedV2;
            }

            if (type == typeof(LessonRevisedV1))
            {
                return ContractJsonContext.Default.LessonRevisedV1;
            }

            if (type == typeof(IntegrationStateV1))
            {
                return ContractJsonContext.Default.IntegrationStateV1;
            }

            if (type == typeof(EnrollmentConfirmedV1))
            {
                return ContractJsonContext.Default.EnrollmentConfirmedV1;
            }

            if (type == typeof(EnrollmentRejectedV1))
            {
                return ContractJsonContext.Default.EnrollmentRejectedV1;
            }

            return null;
        }
    }
}