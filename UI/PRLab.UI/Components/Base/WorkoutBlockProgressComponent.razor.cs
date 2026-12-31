using PRLab.UI.Content;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class WorkoutBlockProgressComponent
{
    [Parameter]
    public IReadOnlyList<double>? ProgressValues { get; set; }

    [Parameter]
    public double? OverallProgress { get; set; }

    [Parameter]
    public int SectionCount { get; set; } = 3;

    [Parameter]
    public ProgressBarPreset? Preset { get; set; } = ProgressBarPreset.WorkoutBlock();

    [Parameter]
    public ComponentColors? Colors { get; set; }

    [Parameter]
    public ComponentColors? ProgressColors { get; set; }

    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public string AriaLabel { get; set; } = UIDefaultTexts.Progress.WorkoutBlockLabel;

    [Parameter]
    public string SectionAriaLabelFormat { get; set; } = UIDefaultTexts.Progress.SectionLabelFormat;

    private string SectionAriaLabel(int index) => string.Format(SectionAriaLabelFormat, AriaLabel, index + 1);

    private int EffectiveSectionCount => ProgressValues?.Count ?? SectionCount;

    private string TokenStyle => CssStyleHelper.Build(
        ("--workout-block-progress-width", (Dimensions ?? Preset?.Dimensions ?? ProgressBarPreset.Default.Dimensions).Width is { } width
            ? BaseSizeMapper.GetCssValue(width)
            : "100%"));

    protected override void OnParametersSet() => ArgumentOutOfRangeException.ThrowIfNegative(SectionCount);

    private double GetSectionProgress(int index)
    {
        if (OverallProgress is not { } progress)
        {
            return ProgressValues?[index] ?? 0;
        }

        var normalizedProgress = double.IsNaN(progress) ? 0 : Math.Clamp(progress, 0, 100);
        var distributedProgress = normalizedProgress * EffectiveSectionCount;
        return Math.Clamp(distributedProgress - index * 100d, 0, 100);
    }
}
