using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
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
    public InteractionColors? InteractionColors { get; set; }

    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public ComponentDimensions? ControlDimensions { get; set; }

    [Parameter, EditorRequired]
    public string Label { get; set; } = "Value";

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
    public BaseColor? BackgroundColor { get; set; } = BaseColor.Secondary;

    [Parameter]
    public BaseColor? ControlBackgroundColor { get; set; } = BaseColor.Surface;

    [Parameter]
    public BaseColor Color { get; set; } = BaseColor.Text;

    [Parameter]
    public BaseColor LabelColor { get; set; } = BaseColor.Muted;

    [Parameter]
    public BaseColor? BorderColor { get; set; } = BaseColor.Divider;

    [Parameter]
    public BaseColor? HoverBackgroundColor { get; set; } = BaseColor.ActionNeutral;

    [Parameter]
    public BaseColor? ClickBackgroundColor { get; set; } = BaseColor.AccentTint50;

    [Parameter]
    public BaseRadius Radius { get; set; } = BaseRadius.Radius16;

    [Parameter]
    public BaseRadius ControlRadius { get; set; } = BaseRadius.Radius10;

    [Parameter]
    public BaseHeight Height { get; set; } = BaseHeight.Height44;

    private BaseWidth? _width = BaseWidth.Width171;
    private BaseWidth? _controlWidth;
    private BaseColor? _containerBorder;
    private InteractionColors _controlInteraction = NumericStepperPreset.Default.InteractionColors;

    private ComponentColors ButtonColors => new()
    {
        TextColor = Color,
        BackgroundColor = ControlBackgroundColor
    };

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
        ("--stepper-background", BaseColorMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--stepper-control-background", BaseColorMapper.GetCssValueOrDefault(ControlBackgroundColor)),
        ("--stepper-color", BaseColorMapper.GetCssValue(Color)),
        ("--stepper-border", BaseColorMapper.GetCssValueOrDefault(BorderColor)),
        ("--stepper-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--stepper-control-radius", BaseRadiusMapper.GetCssValue(ControlRadius)),
        ("--stepper-height", BaseHeightMapper.GetCssValue(Height)),
        ("--stepper-width", _width is { } width ? BaseWidthMapper.GetCssValue(width) : "100%"),
        ("--stepper-control-width", _controlWidth is { } controlWidth ? BaseWidthMapper.GetCssValue(controlWidth) : "2.25rem"),
        ("--stepper-container-border", BaseColorMapper.GetCssValueOrDefault(_containerBorder)));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var effectivePreset = Preset;
        if (parameters.TryGetValue<NumericStepperPreset?>(nameof(Preset), out var preset))
        {
            effectivePreset = preset;
            ApplyPreset(preset ?? NumericStepperPreset.Default);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(Colors), out var colors))
        {
            ApplyColors(colors ?? (effectivePreset ?? NumericStepperPreset.Default).Colors);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(ControlColors), out var controlColors))
        {
            ApplyControlColors(controlColors ?? (effectivePreset ?? NumericStepperPreset.Default).ControlColors);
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
        ApplyControlColors(preset.ControlColors);
        ApplyInteractionColors(preset.InteractionColors);
        ApplyDimensions(preset.Dimensions);
        ApplyControlDimensions(preset.ControlDimensions);
        InputMode = preset.InputMode;
        Step = preset.Step;
        Min = preset.Min;
        Max = preset.Max;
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
