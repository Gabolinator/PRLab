using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using PRLab.UI.Content;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class ExpandableCardComponent
{
    [Parameter] public RenderFragment? HeaderContent { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public bool Expanded { get; set; }
    [Parameter] public EventCallback<bool> ExpandedChanged { get; set; }
    [Parameter] public EventCallback<MouseEventArgs> OnClick { get; set; }
    [Parameter] public bool? ToggleOnClick { get; set; } = ExpansionIndicatorPreset.Default.ToggleOnClick;
    [Parameter] public ExpandableCardPreset? ExpandablePreset { get; set; }
    [Parameter] public CardPreset? Preset { get; set; }
    [Parameter] public CardStyle? Style { get; set; }
    [Parameter] public CollapseAnimation? Animation { get; set; }
    [Parameter] public ExpansionIndicatorPreset? IndicatorPreset { get; set; }
    [Parameter] public bool ShowIndicator { get; set; } = ExpansionIndicatorPreset.Default.ShowIndicator;
    [Parameter] public IconType? ExpandedIcon { get; set; } = ExpansionIndicatorPreset.Default.ExpandedIcon;
    [Parameter] public IconType? CollapsedIcon { get; set; } = ExpansionIndicatorPreset.Default.CollapsedIcon;
    [Parameter] public ColorToken? ExpandedIconColor { get; set; } = ExpansionIndicatorPreset.Default.ExpandedIconColor;
    [Parameter] public ColorToken? CollapsedIconColor { get; set; } = ExpansionIndicatorPreset.Default.CollapsedIconColor;
    [Parameter] public string? ExpandLabel { get; set; } = ExpansionIndicatorPreset.Default.ExpandLabel;
    [Parameter] public string? CollapseLabel { get; set; } = ExpansionIndicatorPreset.Default.CollapseLabel;
    [Parameter] public string? ExpandAriaLabel { get; set; }
    [Parameter] public string? CollapseAriaLabel { get; set; }
    [Parameter] public ComponentTypography? ExpandLabelTypography { get; set; }
    [Parameter] public ComponentTypography? CollapseLabelTypography { get; set; }
    [Parameter] public ColorToken ExpandLabelColor { get; set; } = ExpansionIndicatorPreset.Default.ExpandLabelColor;
    [Parameter] public ColorToken CollapseLabelColor { get; set; } = ExpansionIndicatorPreset.Default.CollapseLabelColor;

    private readonly string _contentId = $"card-content-{Guid.NewGuid():N}";
    private bool _rotateCollapsedIcon = ExpansionIndicatorPreset.Default.RotateCollapsedIcon;
    private IconType? CurrentIcon => Expanded ? ExpandedIcon : CollapsedIcon;
    private ColorToken? CurrentIconColor => Expanded ? ExpandedIconColor : CollapsedIconColor;
    private bool RotateIndicator => !Expanded && _rotateCollapsedIcon;
    private string? CurrentLabel => Expanded ? CollapseLabel : ExpandLabel;
    private ExpandableCardPreset EffectiveExpandablePreset => ExpandablePreset ?? ExpandableCardPreset.Default;
    private CardPreset EffectiveCardPreset => Preset ?? EffectiveExpandablePreset.Card;
    private ExpansionIndicatorPreset EffectiveIndicatorPreset => IndicatorPreset ?? EffectiveExpandablePreset.Indicator;
    private CollapseAnimation EffectiveAnimation => Animation ?? EffectiveExpandablePreset.Animation;
    private ComponentTypography CurrentLabelTypography => Expanded
        ? CollapseLabelTypography ?? EffectiveIndicatorPreset.CollapseLabelTypography
        : ExpandLabelTypography ?? EffectiveIndicatorPreset.ExpandLabelTypography;
    private ColorToken CurrentLabelColor => Expanded ? CollapseLabelColor : ExpandLabelColor;
    private string AccessibleLabel => Expanded
        ? ResolveAccessibleLabel(CollapseAriaLabel, CollapseLabel, UIDefaultTexts.Card.Collapse)
        : ResolveAccessibleLabel(ExpandAriaLabel, ExpandLabel, UIDefaultTexts.Card.Expand);
    private bool HasVisibleIndicator => (ShowIndicator && CurrentIcon is not null) || !string.IsNullOrWhiteSpace(CurrentLabel);
    private bool CanToggleFromSurface => ToggleOnClick ?? (ChildContent is not null && !HasVisibleIndicator);

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var hasExpandablePreset = parameters.TryGetValue<ExpandableCardPreset?>(nameof(ExpandablePreset), out var expandablePreset);
        var hasIndicatorPreset = parameters.TryGetValue<ExpansionIndicatorPreset?>(nameof(IndicatorPreset), out var indicatorPreset);
        if (hasExpandablePreset)
        {
            Preset = null;
            Style = null;
            Animation = null;
            IndicatorPreset = null;
        }

        if (hasExpandablePreset || hasIndicatorPreset)
        {
            var composite = hasExpandablePreset ? expandablePreset ?? ExpandableCardPreset.Default : EffectiveExpandablePreset;
            ApplyIndicatorPreset(indicatorPreset ?? composite.Indicator);
        }

        if (parameters.TryGetValue<IconType?>(nameof(CollapsedIcon), out _))
        {
            _rotateCollapsedIcon = false;
        }

        return base.SetParametersAsync(parameters);
    }

    private Task ToggleAsync() => ExpandedChanged.InvokeAsync(!Expanded);

    private void ApplyIndicatorPreset(ExpansionIndicatorPreset preset)
    {
        ExpandedIcon = preset.ExpandedIcon;
        CollapsedIcon = preset.CollapsedIcon;
        ExpandedIconColor = preset.ExpandedIconColor;
        CollapsedIconColor = preset.CollapsedIconColor;
        _rotateCollapsedIcon = preset.RotateCollapsedIcon;
        ShowIndicator = preset.ShowIndicator;
        ToggleOnClick = preset.ToggleOnClick;
        ExpandLabel = preset.ExpandLabel;
        CollapseLabel = preset.CollapseLabel;
        ExpandAriaLabel = preset.ExpandAriaLabel;
        CollapseAriaLabel = preset.CollapseAriaLabel;
        ExpandLabelTypography = preset.ExpandLabelTypography;
        CollapseLabelTypography = preset.CollapseLabelTypography;
        ExpandLabelColor = preset.ExpandLabelColor;
        CollapseLabelColor = preset.CollapseLabelColor;
    }

    private static string ResolveAccessibleLabel(string? ariaLabel, string? label, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(ariaLabel))
        {
            return ariaLabel;
        }

        return string.IsNullOrWhiteSpace(label) ? fallback : label;
    }

    private async Task HandleCardClickAsync(MouseEventArgs args)
    {
        var requestedExpansion = !Expanded;
        var toggleFromSurface = CanToggleFromSurface;
        await OnClick.InvokeAsync(args);
        if (toggleFromSurface)
        {
            await ExpandedChanged.InvokeAsync(requestedExpansion);
        }
    }

    private Task HandleContentClickAsync(MouseEventArgs args) =>
        CanToggleFromSurface ? OnClick.InvokeAsync(args) : Task.CompletedTask;
}
