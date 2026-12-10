using Learning.Infrastructure.Read;

using Shouldly;

namespace Learning.Infrastructure.Tests
{
    public sealed class LessonHtmlTests
    {
        [Fact]
        public void Script_tag_is_stripped_from_lesson_html()
        {
            const string markdown = "<script>alert(1)</script>\n\n```\nvar x = 1;\n```";

            string html = LessonHtml.Render(markdown);

            html.Contains("<script", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            (html.Contains("<pre", StringComparison.Ordinal) || html.Contains("<code", StringComparison.Ordinal)).ShouldBeTrue();
        }

        [Fact]
        public void Iframe_and_event_handler_are_stripped_from_lesson_html()
        {
            const string markdown = "<iframe src=\"https://evil.test\"></iframe>\n\n<p onclick=\"alert(1)\">zostaje</p>";

            string html = LessonHtml.Render(markdown);

            html.Contains("<iframe", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            html.Contains("onclick", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            html.ShouldContain("zostaje");
        }

        [Fact]
        public void Javascript_link_is_stripped_and_https_link_stays()
        {
            const string markdown = "[zly](javascript:alert(1)) i [docs](https://jjdevhub.dev/a)";

            string html = LessonHtml.Render(markdown);

            html.Contains("javascript:", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            html.ShouldContain("https://jjdevhub.dev/a");
        }

        [Fact]
        public void Empty_markdown_renders_empty_html()
        {
            LessonHtml.Render(null).ShouldBe("");
            LessonHtml.Render("").ShouldBe("");
        }
    }
}