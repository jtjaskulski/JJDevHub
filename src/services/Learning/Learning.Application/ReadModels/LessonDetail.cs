using System.Text.Json.Serialization;

namespace Learning.Application.ReadModels
{
    public sealed record LessonDetail(
        string Slug,
        string? CourseSlug,
        string Title,
        string Html,
        int Order,
        string Visibility,
        string? Level,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? TitlePl = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? TitleEn = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? BodyPl = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? BodyEn = null);
}