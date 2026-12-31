using PRLab.UI.Content;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record ProgressBarPreset
{
    public ComponentColors Colors { get; init; } = new() { BackgroundColor = SemanticColor.SurfaceSecondary };
    public ComponentColors? ProgressColors { get; init; }
    public ProgressBarVariant Variant { get; init; } = ProgressBarVariant.WorkoutBlock;
    public ComponentDimensions Dimensions { get; init; } = new() { Height = BaseSize.Size2, Radius = BaseRadius.Radius1 };
    public string AriaLabel { get; init; } = UIDefaultTexts.Progress.Label;
    public BaseRadius? ProgressRadius { get; init; }

    public ColorToken? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public ColorToken? ProgressColor { get => ProgressColors?.BackgroundColor; init => ProgressColors = (ProgressColors ?? new ComponentColors()) with { BackgroundColor = value }; }
    public BaseSize Height { get => Dimensions.Height; init => Dimensions = Dimensions with { Height = value }; }
    public BaseRadius Radius { get => Dimensions.Radius; init => Dimensions = Dimensions with { Radius = value }; }
    public BaseSize? Width { get => Dimensions.Width; init => Dimensions = Dimensions with { Width = value }; }

    public static ProgressBarPreset Default { get; } = new();

    public static ProgressBarPreset WorkoutBlock() => Default;

    public static ProgressBarPreset Timer() => Default with
    {
        Colors = Default.Colors with { BackgroundColor = SemanticColor.SurfaceInverseMuted },
        Variant = ProgressBarVariant.Timer,
        Dimensions = Default.Dimensions with { Height = BaseSize.Size1Half, Radius = BaseRadius.Radius1 }
    };
}
