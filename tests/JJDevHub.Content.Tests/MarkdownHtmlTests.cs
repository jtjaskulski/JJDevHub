using JJDevHub.Content;

using Shouldly;

namespace JJDevHub.Content.Tests
{
    public sealed class MarkdownHtmlTests
    {
        [Fact]
        public void Script_tag_is_stripped()
        {
            const string markdown = "<script>alert(1)</script>\n\n```\nvar x = 1;\n```";

            string html = MarkdownHtml.Render(markdown);

            html.Contains("<script", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            (html.Contains("<pre", StringComparison.Ordinal) || html.Contains("<code", StringComparison.Ordinal)).ShouldBeTrue();
        }

        [Fact]
        public void Iframe_and_event_handler_are_stripped()
        {
            const string markdown = "<iframe src=\"https://evil.test\"></iframe>\n\n<p onclick=\"alert(1)\">zostaje</p>";

            string html = MarkdownHtml.Render(markdown);

            html.Contains("<iframe", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            html.Contains("onclick", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            html.ShouldContain("zostaje");
        }

        [Fact]
        public void Javascript_link_is_stripped_and_https_link_stays()
        {
            const string markdown = "[zly](javascript:alert(1)) i [docs](https://jjdevhub.dev/a)";

            string html = MarkdownHtml.Render(markdown);

            html.Contains("javascript:", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            html.ShouldContain("https://jjdevhub.dev/a");
        }

        [Fact]
        public void Data_uri_is_stripped_and_https_link_stays()
        {
            const string markdown = "[plik](data:text/html,alert(1)) i [docs](https://jjdevhub.dev/a)";

            string html = MarkdownHtml.Render(markdown);

            html.Contains("data:", StringComparison.OrdinalIgnoreCase).ShouldBeFalse();
            html.ShouldContain("https://jjdevhub.dev/a");
        }

        [Fact]
        public void Empty_markdown_renders_empty_html()
        {
            MarkdownHtml.Render(null).ShouldBe("");
            MarkdownHtml.Render("").ShouldBe("");
        }
    }
}