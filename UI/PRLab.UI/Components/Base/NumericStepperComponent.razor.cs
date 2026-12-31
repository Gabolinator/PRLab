using PRLab.UI.Models.Content;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class NumericStepperComponent
{
    [Parameter]
    public NumericStepperPreset? Preset { get; set; }

    [Parameter]
    public ComponentColors? Colors { get; set; }

    [Parameter]
    public ComponentColors? ControlColors { get; set; }

    [Parameter]
    public ComponentColors? InputColors { get; set; }

    [Parameter]
    public ComponentColors? ButtonColors { get; set; }

    [Parameter]
    public InteractionColors? InteractionColors { get; set; }

    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public ComponentDimensions? ControlDimensions { get; set; }

    [Parameter]
    public ComponentTypography? LabelTypography { get; set; }

    [Parameter]
    public ComponentTypography? InputTypography { get; set; }

    [Parameter]
    public ComponentTypography? ButtonTypography { get; set; }

    [Parameter]
    public NumericStepperTexts? Texts { get; set; }

    [Parameter]
    public string Label { get; set; } = NumericStepperPreset.Default.Texts.Label;

    [Parameter]
    public decimal Value { get; set; }

    [Parameter]
    public EventCallback<decimal> ValueChanged { get; set; }

    [Parameter]
    public decimal Min { get; set; }

    [Parameter]
    public decimal Max { get; set; } = decimal.MaxValue;

    [Parameter]
    public decimal Step { get; set; } = 1;

    [Parameter]
    public NumericInputMode InputMode { get; set; } = NumericInputMode.Decimal;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public ColorToken? BackgroundColor { get; set; } = SemanticColor.SurfaceSecondary;

    [Parameter]
    public ColorToken? ControlBackgroundColor { get; set; } = SemanticColor.Surface;

    [Parameter]
    public ColorToken Color { get; set; } = SemanticColor.Foreground;

    [Parameter]
    public ColorToken LabelColor { get; set; } = SemanticColor.ForegroundMuted;

    [Parameter]
    public ColorToken? BorderColor { get; set; } = SemanticColor.Border;

    [Parameter]
    public ColorToken? HoverBackgroundColor { get; set; } = SemanticColor.SurfaceNeutral;

    [Parameter]
    public ColorToken? ClickBackgroundColor { get; set; } = SemanticColor.PrimarySubtle;

    [Parameter]
    public BaseRadius Radius { get; set; } = BaseRadius.Radius4;

    [Parameter]
    public BaseRadius ControlRadius { get; set; } = BaseRadius.Radius2;

    [Parameter]
    public BaseSize Height { get; set; } = BaseSize.Size11;

    private NumericStepperTexts _effectiveTexts = NumericStepperPreset.Default.Texts;

    private string DecreaseAriaLabel => string.Format(_effectiveTexts.DecreaseAriaLabelFormat, Label);
    private string IncreaseAriaLabel => string.Format(_effectiveTexts.IncreaseAriaLabelFormat, Label);

    private BaseSize? _width = BaseSize.Size44;
    private BaseSize? _controlWidth;
    private ColorToken? _containerBorder;
    private InteractionColors _controlInteraction = NumericStepperPreset.Default.InteractionColors;

    private ComponentTypography EffectiveLabelTypography =>
        LabelTypography ?? (Preset ?? NumericStepperPreset.Default).LabelTypography;

    private ComponentTypography EffectiveInputTypography =>
        InputTypography ?? (Preset ?? NumericStepperPreset.Default).InputTypography;

    private ComponentTypography EffectiveButtonTypography =>
        ButtonTypography ?? (Preset ?? NumericStepperPreset.Default).ButtonTypography;

    private ComponentColors _buttonColors = NumericStepperPreset.Default.ButtonColors;

    private ComponentDimensions ButtonDimensions => new()
    {
        Radius = ControlRadius,
        Height = Height
    };

    private InteractionColors ButtonInteractionColors => _controlInteraction with
    {
        HoverBackgroundColor = HoverBackgroundColor,
        ClickBackgroundColor = ClickBackgroundColor
    };

    private readonly string _inputId = $"numeric-stepper-{Guid.NewGuid():N}";

    private bool IsInteger => InputMode == NumericInputMode.Integer;

    private string InputStep => IsInteger ? "1" : "any";
    private string InputKeyboard => IsInteger ? "numeric" : "decimal";

    private string TokenStyle => CssStyleHelper.Build(
        ("--stepper-background", ColorTokenMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--stepper-control-background", ColorTokenMapper.GetCssValueOrDefault(ControlBackgroundColor)),
        ("--stepper-color", ColorTokenMapper.GetCssValue(Color)),
        ("--stepper-border", ColorTokenMapper.GetCssValueOrDefault(BorderColor)),
        ("--stepper-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--stepper-control-radius", BaseRadiusMapper.GetCssValue(ControlRadius)),
        ("--stepper-height", BaseSizeMapper.GetCssValue(Height)),
        ("--stepper-width", _width is { } width ? BaseSizeMapper.GetCssValue(width) : "100%"),
        ("--stepper-control-width", _controlWidth is { } controlWidth ? BaseSizeMapper.GetCssValue(controlWidth) : BaseSizeMapper.GetCssValue(BaseSize.Size9)),
        ("--stepper-container-border", ColorTokenMapper.GetCssValueOrDefault(_containerBorder)),
        ("--stepper-input-size", TextSizeMapper.GetCssValue(EffectiveInputTypography.Size)),
        ("--stepper-input-weight", TextWeightMapper.GetCssValue(EffectiveInputTypography.Weight)),
        ("--stepper-input-font", TextFontMapper.GetCssValue(EffectiveInputTypography.Font)));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var effectivePreset = Preset;
        if (parameters.TryGetValue<NumericStepperPreset?>(nameof(Preset), out var preset))
        {
            effectivePreset = preset;
            ApplyPreset(preset ?? NumericStepperPreset.Default);
        }

        if (parameters.TryGetValue<NumericStepperTexts?>(nameof(Texts), out var texts))
        {
            ApplyTexts(texts ?? (effectivePreset ?? NumericStepperPreset.Default).Texts);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(Colors), out var colors))
        {
            ApplyColors(colors ?? (effectivePreset ?? NumericStepperPreset.Default).Colors);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(ControlColors), out var controlColors))
        {
            if (controlColors is null)
            {
                ApplyInputColors((effectivePreset ?? NumericStepperPreset.Default).InputColors);
                _buttonColors = (effectivePreset ?? NumericStepperPreset.Default).ButtonColors;
            }
            else
            {
                ApplyControlColors(controlColors);
            }
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(InputColors), out var inputColors))
        {
            ApplyInputColors(inputColors ?? (effectivePreset ?? NumericStepperPreset.Default).InputColors);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(ButtonColors), out var buttonColors))
        {
            _buttonColors = buttonColors ?? (effectivePreset ?? NumericStepperPreset.Default).ButtonColors;
        }

        if (parameters.TryGetValue<InteractionColors?>(nameof(InteractionColors), out var interactionColors))
        {
            ApplyInteractionColors(interactionColors ?? (effectivePreset ?? NumericStepperPreset.Default).InteractionColors);
        }

        if (parameters.TryGetValue<ComponentDimensions?>(nameof(Dimensions), out var dimensions))
        {
            ApplyDimensions(dimensions ?? (effectivePreset ?? NumericStepperPreset.Default).Dimensions);
        }

        if (parameters.TryGetValue<ComponentDimensions?>(nameof(ControlDimensions), out var controlDimensions))
        {
            ApplyControlDimensions(controlDimensions ?? (effectivePreset ?? NumericStepperPreset.Default).ControlDimensions);
        }

        // Preserve the existing shared scalar overrides for both controls.
        if (parameters.TryGetValue<ColorToken>(nameof(Color), out var color))
        {
            _buttonColors = _buttonColors with { TextColor = color };
        }

        if (parameters.TryGetValue<ColorToken?>(nameof(ControlBackgroundColor), out var backgroundColor))
        {
            _buttonColors = _buttonColors with { BackgroundColor = backgroundColor };
        }

        return base.SetParametersAsync(parameters);
    }

    protected override void OnParametersSet()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Step);
        ArgumentOutOfRangeException.ThrowIfLessThan(Max, Min);

        if (IsInteger && (decimal.Truncate(Step) != Step ||
                          decimal.Truncate(Min) != Min ||
                          decimal.Truncate(Max) != Max ||
                          decimal.Truncate(Value) != Value))
        {
            throw new ArgumentException("Integer mode requires whole-number values, bounds and step.");
        }
    }

    private void ApplyPreset(NumericStepperPreset preset)
    {
        ApplyColors(preset.Colors);
        ApplyInputColors(preset.InputColors);
        _buttonColors = preset.ButtonColors;
        ApplyInteractionColors(preset.InteractionColors);
        ApplyDimensions(preset.Dimensions);
        ApplyControlDimensions(preset.ControlDimensions);
        LabelTypography = null;
        InputTypography = null;
        ButtonTypography = null;
        Texts = null;
        ApplyTexts(preset.Texts);
        InputMode = preset.InputMode;
        Step = preset.Step;
        Min = preset.Min;
        Max = preset.Max;
    }

    private void ApplyTexts(NumericStepperTexts texts)
    {
        _effectiveTexts = texts;
        Label = texts.Label;
    }

    private Task ChangeByStep(int direction)
    {
        decimal nextValue;
        try
        {
            nextValue = Value + direction * Step;
        }
        catch (OverflowException)
        {
            nextValue = direction > 0 ? Max : Min;
        }

        return UpdateValue(nextValue);
    }

    private Task UpdateValue(decimal value)
    {
        if (IsInteger && decimal.Truncate(value) != value)
        {
            return Task.CompletedTask;
        }

        var nextValue = Math.Clamp(value, Min, Max);
        return Disabled || nextValue == Value
            ? Task.CompletedTask
            : ValueChanged.InvokeAsync(nextValue);
    }

    private void ApplyColors(ComponentColors style)
    {
        LabelColor = style.TextColor;
        _containerBorder = style.BorderColor;
        BackgroundColor = style.BackgroundColor;
    }

    private void ApplyControlColors(ComponentColors style)
    {
        ApplyInputColors(style);
        _buttonColors = _buttonColors with
        {
            TextColor = style.TextColor,
            BackgroundColor = style.BackgroundColor
        };
    }

    private void ApplyInputColors(ComponentColors style)
    {
        Color = style.TextColor;
        ControlBackgroundColor = style.BackgroundColor;
        BorderColor = style.BorderColor;
    }

    private void ApplyInteractionColors(InteractionColors style)
    {
        _controlInteraction = style;
        HoverBackgroundColor = style.HoverBackgroundColor;
        ClickBackgroundColor = style.ClickBackgroundColor;
    }

    private void ApplyDimensions(ComponentDimensions style)
    {
        Radius = style.Radius;
        _width = style.Width;
    }

    private void ApplyControlDimensions(ComponentDimensions style)
    {
        ControlRadius = style.Radius;
        Height = style.Height;
        _controlWidth = style.Width;
    }
}
