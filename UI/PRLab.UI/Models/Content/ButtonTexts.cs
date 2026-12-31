namespace PRLab.UI.Models.Content;

public sealed record ButtonTexts
{
    public string? Text { get; init; } = string.Empty;
    public string? Detail { get; init; }
    public string? AriaLabel { get; init; }
}
