namespace PRLab.Formatting.Models;

public enum DocumentFormat
{
    PlainText,
    Markdown
}

public sealed record DocumentFormatDefinition(DocumentFormat Format, string Id, string DisplayName, string Extension, string ContentType)
{
    public static DocumentFormatDefinition PlainText { get; } = new(DocumentFormat.PlainText, "plain-text", "Plain Text", ".txt", "text/plain");
    public static DocumentFormatDefinition Markdown { get; } = new(DocumentFormat.Markdown, "markdown", "Markdown", ".md", "text/markdown");
}

public sealed record FormattedDocument(DocumentFormatDefinition Format, ReadOnlyMemory<byte> Content);
