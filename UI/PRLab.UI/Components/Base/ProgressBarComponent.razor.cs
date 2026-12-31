using System.Globalization;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;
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
    public string AriaLabel { get; set; } = "Progress";

    [Parameter]
    public BaseColor? BackgroundColor { get; set; } = ProgressBarPreset.Default.BackgroundColor;

    [Parameter]
    public BaseColor? ProgressColor { get; set; } = ProgressBarPreset.Default.ProgressColor;

    [Parameter]
    public BaseHeight Height { get; set; } = ProgressBarPreset.Default.Height;

    [Parameter]
    public BaseRadius Radius { get; set; } = ProgressBarPreset.Default.Radius;

    [Parameter]
    public BaseRadius? ProgressRadius { get; set; }

    [Parameter]
    public BaseWidth? Width { get; set; }

    private double ClampedValue => double.IsNaN(Value) ? 0 : Math.Clamp(Value, 0, 100);

    private string FormattedValue => ClampedValue.ToString("0.###", CultureInfo.InvariantCulture);

    private string TokenStyle => CssStyleHelper.Build(
        ("--progress-value", FormattedValue + "%"),
        ("--progress-background", BaseColorMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--progress-fill", BaseColorMapper.GetCssValueOrDefault(ProgressColor)),
        ("--progress-height", BaseHeightMapper.GetCssValue(Height)),
        ("--progress-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--progress-fill-radius", BaseRadiusMapper.GetCssValue(ProgressRadius ?? Radius)),
        ("--progress-width", Width is { } width ? BaseWidthMapper.GetCssValue(width) : "100%"));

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
            ProgressColor = (progressColors ?? fallback.ProgressColors).BackgroundColor;
        }

        if (parameters.TryGetValue<ComponentDimensions?>(nameof(Dimensions), out var dimensions))
        {
            ApplyDimensions(dimensions ?? fallback.Dimensions);
        }

        return base.SetParametersAsync(parameters);
    }

    private void ApplyPreset(ProgressBarPreset preset)
    {
        BackgroundColor = preset.Colors.BackgroundColor;
        ProgressColor = preset.ProgressColors.BackgroundColor;
        ProgressRadius = preset.ProgressRadius;
        ApplyDimensions(preset.Dimensions);
    }

    private void ApplyDimensions(ComponentDimensions dimensions)
    {
        Height = dimensions.Height;
        Radius = dimensions.Radius;
        Width = dimensions.Width;
    }
}
