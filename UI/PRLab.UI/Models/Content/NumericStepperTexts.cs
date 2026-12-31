using PRLab.UI.Content;

namespace PRLab.UI.Models.Content;

public sealed record NumericStepperTexts
{
    public string Label { get; init; } = UIDefaultTexts.NumericStepper.Label;
    public string DecreaseText { get; init; } = UIDefaultTexts.NumericStepper.Decrease;
    public string IncreaseText { get; init; } = UIDefaultTexts.NumericStepper.Increase;
    public string DecreaseAriaLabelFormat { get; init; } = UIDefaultTexts.NumericStepper.DecreaseLabelFormat;
    public string IncreaseAriaLabelFormat { get; init; } = UIDefaultTexts.NumericStepper.IncreaseLabelFormat;
    public string? InputAriaLabel { get; init; }
}
