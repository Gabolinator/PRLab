namespace PRLab.UI.Models.Styles;

public sealed record CollapseAnimation
{
    public bool Enabled { get; init; } = true;
    public TimeSpan Duration { get; init; } = TimeSpan.FromMilliseconds(250);
    public string Easing { get; init; } = "ease-in-out";
}
