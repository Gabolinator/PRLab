using System.Globalization;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class ProgressBarComponent
{
    [Parameter]
    public ProgressBarPreset? Preset { get; set; }

    [Parameter]
    public ComponentColors? Colors { get; set; }

    [Parameter]
    public ComponentColors? ProgressColors { get; set; }

    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public double Value { get; set; }

    [Parameter]
    public string AriaLabel { get; set; } = ProgressBarPreset.Default.AriaLabel;

    [Parameter]
    public ColorToken? BackgroundColor { get; set; } = ProgressBarPreset.Default.BackgroundColor;

    [Parameter]
    public ColorToken? ProgressColor { get; set; } = ProgressBarPreset.Default.ProgressColor;

    [Parameter]
    public BaseSize Height { get; set; } = ProgressBarPreset.Default.Height;

    [Parameter]
    public BaseRadius Radius { get; set; } = ProgressBarPreset.Default.Radius;

    [Parameter]
    public BaseRadius? ProgressRadius { get; set; }

    [Parameter]
    public BaseSize? Width { get; set; }

    private bool _useVariantProgressColor = true;

    private string VariantClass => (Preset ?? ProgressBarPreset.Default).Variant == ProgressBarVariant.Timer ? " timer-progress-bar" : string.Empty;

    private double ClampedValue => double.IsNaN(Value) ? 0 : Math.Clamp(Value, 0, 100);

    private string FormattedValue => ClampedValue.ToString("0.###", CultureInfo.InvariantCulture);

    private string TokenStyle => CssStyleHelper.Build(
        ("--progress-value", FormattedValue + "%"),
        ("--progress-background", ColorTokenMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--progress-fill", _useVariantProgressColor ? "var(--progress-default-fill)" : ColorTokenMapper.GetCssValueOrDefault(ProgressColor)),
        ("--progress-height", BaseSizeMapper.GetCssValue(Height)),
        ("--progress-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--progress-fill-radius", BaseRadiusMapper.GetCssValue(ProgressRadius ?? Radius)),
        ("--progress-width", Width is { } width ? BaseSizeMapper.GetCssValue(width) : "100%"));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var effectivePreset = Preset;
        if (parameters.TryGetValue<ProgressBarPreset?>(nameof(Preset), out var preset))
        {
            effectivePreset = preset;
            ApplyPreset(preset ?? ProgressBarPreset.Default);
        }

        var fallback = effectivePreset ?? ProgressBarPreset.Default;

        if (parameters.TryGetValue<ComponentColors?>(nameof(Colors), out var colors))
        {
            BackgroundColor = (colors ?? fallback.Colors).BackgroundColor;
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(ProgressColors), out var progressColors))
        {
            var style = progressColors ?? fallback.ProgressColors;
            _useVariantProgressColor = style is null;
            ProgressColor = style?.BackgroundColor;
        }

        if (parameters.TryGetValue<ComponentDimensions?>(nameof(Dimensions), out var dimensions))
        {
            ApplyDimensions(dimensions ?? fallback.Dimensions);
        }

        if (parameters.TryGetValue<ColorToken?>(nameof(ProgressColor), out _))
        {
            _useVariantProgressColor = false;
        }

        return base.SetParametersAsync(parameters);
    }

    private void ApplyPreset(ProgressBarPreset preset)
    {
        BackgroundColor = preset.Colors.BackgroundColor;
        _useVariantProgressColor = preset.ProgressColors is null;
        ProgressColor = preset.ProgressColors?.BackgroundColor;
        ProgressRadius = preset.ProgressRadius;
        AriaLabel = preset.AriaLabel;
        ApplyDimensions(preset.Dimensions);
    }

    private void ApplyDimensions(ComponentDimensions dimensions)
    {
        Height = dimensions.Height;
        Radius = dimensions.Radius;
        Width = dimensions.Width;
    }
}
