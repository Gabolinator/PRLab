using PRLab.UI.Content;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Models.Presets;

public sealed record ExpansionIndicatorPreset
{
    public bool ShowIndicator { get; init; } = true;
    public IconType? ExpandedIcon { get; init; } = IconType.ChevronUp;
    public IconType? CollapsedIcon { get; init; } = IconType.ChevronUp;
    public ColorToken? ExpandedIconColor { get; init; } = SemanticColor.Foreground;
    public ColorToken? CollapsedIconColor { get; init; } = SemanticColor.Foreground;
    public bool RotateCollapsedIcon { get; init; } = true;
    public bool? ToggleOnClick { get; init; }
    public string? ExpandLabel { get; init; } = UIDefaultTexts.Card.Expand;
    public string? CollapseLabel { get; init; } = UIDefaultTexts.Card.Collapse;
    public string? ExpandAriaLabel { get; init; }
    public string? CollapseAriaLabel { get; init; }
    public ComponentTypography ExpandLabelTypography { get; init; } = new();
    public ComponentTypography CollapseLabelTypography { get; init; } = new();
    public ColorToken ExpandLabelColor { get; init; } = SemanticColor.Foreground;
    public ColorToken CollapseLabelColor { get; init; } = SemanticColor.Foreground;

    public static ExpansionIndicatorPreset Default { get; } = new();

    public static ExpansionIndicatorPreset Chevron() => Default;

    public static ExpansionIndicatorPreset PlusMinus() => Default with
    {
        ExpandedIcon = IconType.Minus,
        CollapsedIcon = IconType.Plus,
        RotateCollapsedIcon = false
    };

    public static ExpansionIndicatorPreset Labels(
        string? expandLabel = UIDefaultTexts.Card.Expand,
        string? collapseLabel = UIDefaultTexts.Card.Collapse) => Default with
    {
        ExpandedIcon = null,
        CollapsedIcon = null,
        RotateCollapsedIcon = false,
        ExpandLabel = expandLabel,
        CollapseLabel = collapseLabel
    };

    public static ExpansionIndicatorPreset None() => Labels(null, null);
}
