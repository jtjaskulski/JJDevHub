using Ganss.Xss;

using Markdig;

namespace Learning.Infrastructure.Read
{
    public static class LessonHtml
    {
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().Build();

        private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

        public static string Render(string? markdown)
        {
            if (string.IsNullOrEmpty(markdown))
            {
                return "";
            }

            string html = Markdown.ToHtml(markdown, Pipeline);
            return Sanitizer.Sanitize(html);
        }

        private static HtmlSanitizer CreateSanitizer()
        {
            var sanitizer = new HtmlSanitizer();
            sanitizer.AllowedTags.Clear();
            Add(sanitizer, "h1", "h2", "h3", "h4", "h5", "h6", "p", "ul", "ol", "li", "pre", "code", "a");
            sanitizer.AllowedAttributes.Clear();
            sanitizer.AllowedAttributes.Add("href");
            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedSchemes.Add("http");
            sanitizer.AllowedSchemes.Add("https");
            sanitizer.AllowDataAttributes = false;
            return sanitizer;
        }

        private static void Add(HtmlSanitizer sanitizer, params string[] tags)
        {
            foreach (string tag in tags)
            {
                sanitizer.AllowedTags.Add(tag);
            }
        }
    }
}