using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record ProgressBarPreset
{
    public ComponentColors Colors { get; init; } = new() { BackgroundColor = BaseColor.WorkoutProgressTrack };
    public ComponentColors ProgressColors { get; init; } = new() { BackgroundColor = BaseColor.WorkoutProgress };
    public ComponentDimensions Dimensions { get; init; } = new() { Height = BaseHeight.Height8, Radius = BaseRadius.Radius4 };
    public BaseRadius? ProgressRadius { get; init; }

    public BaseColor? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public BaseColor? ProgressColor { get => ProgressColors.BackgroundColor; init => ProgressColors = ProgressColors with { BackgroundColor = value }; }
    public BaseHeight Height { get => Dimensions.Height; init => Dimensions = Dimensions with { Height = value }; }
    public BaseRadius Radius { get => Dimensions.Radius; init => Dimensions = Dimensions with { Radius = value }; }
    public BaseWidth? Width { get => Dimensions.Width; init => Dimensions = Dimensions with { Width = value }; }

    public static ProgressBarPreset Default { get; } = new();

    public static ProgressBarPreset WorkoutBlock() => Default;

    public static ProgressBarPreset Timer() => Default with
    {
        Colors = Default.Colors with { BackgroundColor = BaseColor.TimerProgressTrack },
        ProgressColors = Default.ProgressColors with { BackgroundColor = BaseColor.TimerProgress },
        Dimensions = Default.Dimensions with { Height = BaseHeight.Height6, Radius = BaseRadius.Radius3 }
    };
}
