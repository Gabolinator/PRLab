using Markdig;
using Markdig.Renderers;
using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabMarkdown
{
    private static readonly MarkdownPipeline pipeline = new MarkdownPipelineBuilder().DisableHtml().Build();

    [Parameter, EditorRequired] public string Content { get; set; } = string.Empty;
    [Parameter] public string? Class { get; set; }

    private MarkupString RenderedContent
    {
        get
        {
            var document = Markdown.Parse(Content ?? string.Empty, pipeline);
            using var output = new StringWriter();
            var renderer = new HtmlRenderer(output) { LinkRewriter = SafeLink };
            pipeline.Setup(renderer);
            renderer.Render(document);
            return new(output.ToString());
        }
    }

    private static string SafeLink(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.Any(char.IsControl))
            return "#";

        var value = url.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var absolute) &&
            absolute.Scheme is "http" or "https" or "mailto")
            return value;

        return !value.Contains(':') && !value.StartsWith("//", StringComparison.Ordinal) &&
            !value.Contains('\\') && Uri.TryCreate(value, UriKind.Relative, out _)
                ? value : "#";
    }
}
