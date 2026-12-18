using System.Text.Json.Serialization;

namespace Learning.Application.ReadModels
{
    public sealed record CourseDetail(
        string Slug,
        string? TechnologySlug,
        string Title,
        string Visibility,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? TitlePl = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? TitleEn = null);
}