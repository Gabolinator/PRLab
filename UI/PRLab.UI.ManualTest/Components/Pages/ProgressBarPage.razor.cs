using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class ProgressBarPage
{
    private double Value { get; set; } = 50;
    private ColorToken? SelectedBackground { get; set; } = ProgressBarPreset.Default.BackgroundColor;
    private ColorToken? SelectedProgressColor { get; set; } = SemanticColor.Primary;
    private BaseHeight SelectedHeight { get; set; } = ProgressBarPreset.Default.Height;
    private BaseRadius SelectedRadius { get; set; } = ProgressBarPreset.Default.Radius;
    private BaseRadius? SelectedProgressRadius { get; set; }

    private ComponentColors PreviewColors => new() { BackgroundColor = SelectedBackground };

    private bool UsePresetProgressColor { get; set; } = true;

    private ComponentColors? PreviewProgressColors => UsePresetProgressColor ? null : new() { BackgroundColor = SelectedProgressColor };

    private ComponentDimensions PreviewDimensions => new()
    {
        Height = SelectedHeight,
        Radius = SelectedRadius
    };
}
