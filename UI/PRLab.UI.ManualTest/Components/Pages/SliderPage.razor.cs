using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class SliderPage
{
    private string? PreviewLabel { get; set; } = SliderPreset.Default.Label;
    private BaseColor? SelectedBackground { get; set; } = SliderPreset.Default.BackgroundColor;
    private BaseColor? SelectedEndBackground { get; set; } = BaseColor.AccentTint50;
    private BaseColor? SelectedBorder { get; set; }
    private BaseColor SelectedLabelColor { get; set; } = SliderPreset.Default.LabelColor;
    private BaseColor? SelectedHandleBackground { get; set; } = SliderPreset.Default.HandleBackgroundColor;
    private BaseColor SelectedHandleIconColor { get; set; } = SliderPreset.Default.HandleIconColor;
    private Icon? SelectedHandleIcon { get; set; } = SliderPreset.Default.HandleIcon;
    private Icon? SelectedTrailingIcon { get; set; }
    private bool PreviewDisabled { get; set; }
    private int CompletionCount { get; set; }
    private string LastCompleted { get; set; } = "None";

    private void RecordCompletion(string name)
    {
        CompletionCount++;
        LastCompleted = name;
    }
}
