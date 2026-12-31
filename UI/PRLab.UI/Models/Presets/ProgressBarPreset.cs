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
    public ComponentDimensions Dimensions { get; init; } = new() { Height = BaseHeight.Height8, Radius = BaseRadius.Radius4 };
    public BaseRadius? ProgressRadius { get; init; }

    public ColorToken? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public ColorToken? ProgressColor { get => ProgressColors?.BackgroundColor; init => ProgressColors = (ProgressColors ?? new ComponentColors()) with { BackgroundColor = value }; }
    public BaseHeight Height { get => Dimensions.Height; init => Dimensions = Dimensions with { Height = value }; }
    public BaseRadius Radius { get => Dimensions.Radius; init => Dimensions = Dimensions with { Radius = value }; }
    public BaseWidth? Width { get => Dimensions.Width; init => Dimensions = Dimensions with { Width = value }; }

    public static ProgressBarPreset Default { get; } = new();

    public static ProgressBarPreset WorkoutBlock() => Default;

    public static ProgressBarPreset Timer() => Default with
    {
        Colors = Default.Colors with { BackgroundColor = SemanticColor.SurfaceInverseMuted },
        Variant = ProgressBarVariant.Timer,
        Dimensions = Default.Dimensions with { Height = BaseHeight.Height6, Radius = BaseRadius.Radius3 }
    };
}
