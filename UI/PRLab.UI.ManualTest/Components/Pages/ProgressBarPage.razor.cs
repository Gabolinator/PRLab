using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class ProgressBarPage
{
    private double Value { get; set; } = 50;
    private BaseColor? SelectedBackground { get; set; } = ProgressBarPreset.Default.BackgroundColor;
    private BaseColor? SelectedProgressColor { get; set; } = ProgressBarPreset.Default.ProgressColor;
    private BaseHeight SelectedHeight { get; set; } = ProgressBarPreset.Default.Height;
    private BaseRadius SelectedRadius { get; set; } = ProgressBarPreset.Default.Radius;
    private BaseRadius? SelectedProgressRadius { get; set; }

    private ComponentColors PreviewColors => new() { BackgroundColor = SelectedBackground };

    private ComponentColors PreviewProgressColors => new() { BackgroundColor = SelectedProgressColor };

    private ComponentDimensions PreviewDimensions => new()
    {
        Height = SelectedHeight,
        Radius = SelectedRadius
    };
}
