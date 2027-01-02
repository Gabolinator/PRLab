using System.Collections.Immutable;
using PRLab.UI.Models.BottomSheets;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record BottomSheetPreset
{
    public ComponentColors Colors { get; init; } = new() { BackgroundColor = SemanticColor.Surface };
    public ColorToken? BackgroundColor { get => Colors.BackgroundColor; init => Colors = Colors with { BackgroundColor = value }; }
    public ComponentDimensions Dimensions { get; init; } = new() { Radius = BaseRadius.Radius8 };
    public ComponentColors HandleColors { get; init; } = new() { BackgroundColor = SemanticColor.ForegroundMuted };
    public ComponentDimensions HandleDimensions { get; init; } = new()
    {
        Height = BaseSize.Size1,
        Width = BaseSize.Size10,
        Radius = BaseRadius.Full
    };
    public ComponentColors BackdropColors { get; init; } = new() { BackgroundColor = PaletteColor.Neutral950 };
    public double BackdropOpacity { get; init; } = 0.45;
    public BaseSize Padding { get; init; } = BaseSize.Size5;
    public BottomSheetHeight Height { get; init; } = BottomSheetHeight.Auto;
    public BottomSheetHeight MaximumHeight { get; init; } = BottomSheetHeight.Full;
    /// <summary>Null fits collapsed content when supplied, otherwise it uses the handle-only height.</summary>
    public BottomSheetHeight? CollapsedHeight { get; init; }
    /// <summary>An empty array uses the existing Height as the single snap point.</summary>
    public ImmutableArray<BottomSheetHeight> SnapPoints { get; init; } = [];
    public int DefaultSnapPointIndex { get; init; }
    public BottomSheetDragOptions DragOptions { get; init; } = new();
    public BottomSheetDismissOptions DismissOptions { get; init; } = new();
    public BottomSheetTexts Texts { get; init; } = new();
    public bool IsModal { get; init; } = true;
    public bool ShowBackdrop { get; init; } = true;

    public static BottomSheetPreset Default { get; } = new();

    public static BottomSheetPreset Modal() => Default;

    public static BottomSheetPreset Persistent() => Default with
    {
        IsModal = false,
        ShowBackdrop = false
    };

    public static BottomSheetPreset Collapsible() => Persistent() with
    {
        DragOptions = Default.DragOptions with { CanCollapse = true }
    };
}

