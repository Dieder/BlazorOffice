using Ganss.Xss;
using Markdig;

namespace BlazorOffice.Client.Components;

public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .DisableHtml()
        .Build();

    public static string ToHtml(string markdown)
    {
        var html = Markdown.ToHtml(markdown, Pipeline);
        return new HtmlSanitizer().Sanitize(html);
    }
}
