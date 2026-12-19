using System.Text.Json.Serialization;

namespace News.Application.ReadModels
{
    public sealed record ArticleDetail(
        string Slug,
        string Title,
        string Html,
        string Visibility,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? TitlePl = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? TitleEn = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? BodyPl = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        string? BodyEn = null);
}