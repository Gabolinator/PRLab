using PRLab.UI.Content;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Sliders;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class SliderComponent : IAsyncDisposable
{
    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    [Parameter]
    public SliderPreset? Preset { get; set; }

    [Parameter]
    public ComponentColors? Colors { get; set; }

    [Parameter]
    public ComponentColors? HandleColors { get; set; }

    [Parameter]
    public InteractionColors? HandleInteractionColors { get; set; }

    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public ComponentTypography? Typography { get; set; }

    [Parameter]
    public ComponentDimensions? HandleDimensions { get; set; }

    [Parameter]
    public string? Label { get; set; } = SliderPreset.Default.Label;

    [Parameter]
    public string? UnlockedLabel { get; set; }

    [Parameter]
    public ColorToken? BackgroundColor { get; set; } = SliderPreset.Default.BackgroundColor;

    [Parameter]
    public ColorToken? EndBackgroundColor { get; set; }

    [Parameter]
    public ColorToken? UnlockedBackgroundColor { get; set; }

    [Parameter]
    public ColorToken? UnlockedLabelColor { get; set; }

    [Parameter]
    public ColorToken? UnlockedHandleBackgroundColor { get; set; }

    [Parameter]
    public ColorToken? UnlockedHandleIconColor { get; set; }

    [Parameter]
    public ColorToken? UnlockedHandleBorderColor { get; set; }

    [Parameter]
    public SliderDragOptions? DragOptions { get; set; }

    [Parameter]
    public bool EnableInertia { get; set; } = SliderPreset.Default.EnableInertia;

    [Parameter]
    public ColorToken? BorderColor { get; set; }

    [Parameter]
    public ColorToken LabelColor { get; set; } = SliderPreset.Default.LabelColor;

    [Parameter]
    public ColorToken? HandleBackgroundColor { get; set; } = SliderPreset.Default.HandleBackgroundColor;

    [Parameter]
    public ColorToken HandleIconColor { get; set; } = SliderPreset.Default.HandleIconColor;

    [Parameter]
    public ColorToken? HandleHoverTextColor { get; set; } = SliderPreset.Default.HandleHoverTextColor;

    [Parameter]
    public ColorToken? HandleHoverIconColor { get; set; } = SliderPreset.Default.HandleHoverIconColor;

    [Parameter]
    public ColorToken? HandleHoverBackgroundColor { get; set; } = SliderPreset.Default.HandleHoverBackgroundColor;

    [Parameter]
    public ColorToken? HandleClickTextColor { get; set; } = SliderPreset.Default.HandleClickTextColor;

    [Parameter]
    public ColorToken? HandleClickIconColor { get; set; } = SliderPreset.Default.HandleClickIconColor;

    [Parameter]
    public ColorToken? HandleClickBackgroundColor { get; set; } = SliderPreset.Default.HandleClickBackgroundColor;

    [Parameter]
    public IconType? HandleIcon { get; set; } = SliderPreset.Default.HandleIcon;

    [Parameter]
    public IconType? UnlockedHandleIcon { get; set; }

    [Parameter]
    public IconType? TrailingIcon { get; set; }

    [Parameter]
    public ColorToken? TrailingIconColor { get; set; }

    [Parameter]
    public BaseSize Height { get; set; } = SliderPreset.Default.Height;

    [Parameter]
    public BaseSize HandleHeight { get; set; } = SliderPreset.Default.HandleHeight;

    [Parameter]
    public BaseRadius Radius { get; set; } = SliderPreset.Default.Radius;

    [Parameter]
    public BaseRadius HandleRadius { get; set; } = SliderPreset.Default.HandleRadius;

    [Parameter]
    public TextSize TextSize { get; set; } = SliderPreset.Default.TextSize;

    [Parameter]
    public TextWeight TextWeight { get; set; } = SliderPreset.Default.TextWeight;

    [Parameter]
    public TextFont Font { get; set; } = SliderPreset.Default.Font;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public string? AriaLabel { get; set; }

    [Parameter]
    public EventCallback OnCompleted { get; set; }

    private bool _useDefaultHandleHoverBackground = true;
    private bool _useDefaultHandleClickBackground = true;
    private BaseSize? _width;
    private ColorToken? _handleBorderColor;
    private ElementReference _sliderElement;
    private IJSObjectReference? _module;
    private IJSObjectReference? _interaction;
    private DotNetObjectReference<SliderComponent>? _reference;
    private bool _completing;

    private ComponentTypography EffectiveTypography => new()
    {
        Size = TextSize,
        Weight = TextWeight,
        Font = Font
    };

    private string AccessibleLabel => AriaLabel ?? Label ?? UIDefaultTexts.Slider.Confirm;

    private SliderDragOptions EffectiveDragOptions => DragOptions ?? (Preset ?? SliderPreset.Default).DragOptions;

    private string TokenStyle => CssStyleHelper.Build(
        ("--slider-background", ColorTokenMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--slider-end-background", ColorTokenMapper.GetCssValueOrDefault(EndBackgroundColor, "var(--slider-background)")),
        ("--slider-unlocked-background", ColorTokenMapper.GetCssValueOrDefault(UnlockedBackgroundColor, "initial")),
        ("--slider-unlocked-label", ColorTokenMapper.GetCssValueOrDefault(UnlockedLabelColor, "initial")),
        ("--slider-unlocked-handle-background", ColorTokenMapper.GetCssValueOrDefault(UnlockedHandleBackgroundColor, "initial")),
        ("--slider-unlocked-handle-icon", ColorTokenMapper.GetCssValueOrDefault(UnlockedHandleIconColor, "initial")),
        ("--slider-unlocked-handle-border", ColorTokenMapper.GetCssValueOrDefault(UnlockedHandleBorderColor, "initial")),
        ("--slider-handle-hover-icon", ColorTokenMapper.GetCssValueOrDefault(HandleHoverIconColor, "initial")),
        ("--slider-handle-click-icon", ColorTokenMapper.GetCssValueOrDefault(HandleClickIconColor, "initial")),
        ("--slider-border", ColorTokenMapper.GetCssValueOrDefault(BorderColor)),
        ("--slider-height", BaseSizeMapper.GetCssValue(Height)),
        ("--slider-handle-size", BaseSizeMapper.GetCssValue(HandleHeight)),
        ("--slider-radius", BaseRadiusMapper.GetCssValue(Radius)),
        ("--slider-width", _width is { } width ? BaseSizeMapper.GetCssValue(width) : "100%"));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        var effectivePreset = Preset;
        if (parameters.TryGetValue<SliderPreset?>(nameof(Preset), out var preset))
        {
            effectivePreset = preset;
            ApplyPreset(preset ?? SliderPreset.Default);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(Colors), out var colors))
        {
            ApplyColors(colors ?? (effectivePreset ?? SliderPreset.Default).Colors);
        }

        if (parameters.TryGetValue<ComponentColors?>(nameof(HandleColors), out var handleColors))
        {
            ApplyHandleColors(handleColors ?? (effectivePreset ?? SliderPreset.Default).HandleColors);
        }

        if (parameters.TryGetValue<InteractionColors?>(nameof(HandleInteractionColors), out var handleInteractionColors))
        {
            var fallback = effectivePreset ?? SliderPreset.Default;
            ApplyHandleInteractionColors(handleInteractionColors ?? fallback.HandleInteractionColors);
            _useDefaultHandleHoverBackground = handleInteractionColors is null && fallback.UseDefaultHandleHoverBackground;
            _useDefaultHandleClickBackground = handleInteractionColors is null && fallback.UseDefaultHandleClickBackground;
        }

        if (parameters.TryGetValue<ComponentDimensions?>(nameof(Dimensions), out var dimensions))
        {
            ApplyDimensions(dimensions ?? (effectivePreset ?? SliderPreset.Default).Dimensions);
        }

        if (parameters.TryGetValue<ComponentDimensions?>(nameof(HandleDimensions), out var handleDimensions))
        {
            ApplyHandleDimensions(handleDimensions ?? (effectivePreset ?? SliderPreset.Default).HandleDimensions);
        }

        if (parameters.TryGetValue<ComponentTypography?>(nameof(Typography), out var typography))
        {
            ApplyTypography(typography ?? (effectivePreset ?? SliderPreset.Default).Typography);
        }

        if (parameters.TryGetValue<ColorToken?>(nameof(HandleHoverBackgroundColor), out _))
        {
            _useDefaultHandleHoverBackground = false;
        }

        if (parameters.TryGetValue<ColorToken?>(nameof(HandleClickBackgroundColor), out _))
        {
            _useDefaultHandleClickBackground = false;
        }

        return base.SetParametersAsync(parameters);
    }

    [JSInvokable]
    public async Task CompleteSlideAsync()
    {
        if (Disabled || _completing)
        {
            return;
        }

        _completing = true;
        try
        {
            await OnCompleted.InvokeAsync();
        }
        finally
        {
            _completing = false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_interaction is not null)
            {
                await _interaction.InvokeVoidAsync("dispose");
                await _interaction.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
        }
        finally
        {
            _reference?.Dispose();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        _module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./_content/PRLab.UI/js/slider.js");
        _reference = DotNetObjectReference.Create(this);
        _interaction = await _module.InvokeAsync<IJSObjectReference>("attach", _sliderElement, _reference);
    }

    protected override void OnParametersSet()
    {
        var options = EffectiveDragOptions;
        if (!double.IsFinite(options.InertiaDeceleration) || options.InertiaDeceleration <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(DragOptions), "Inertia deceleration must be finite and positive.");
        }

        if (!double.IsFinite(options.MinimumInertiaVelocity) || options.MinimumInertiaVelocity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(DragOptions), "Minimum inertia velocity must be finite and nonnegative.");
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.VelocitySampleWindowMilliseconds, nameof(DragOptions));
    }

    private void ApplyPreset(SliderPreset preset)
    {
        ApplyColors(preset.Colors);
        ApplyHandleColors(preset.HandleColors);
        ApplyHandleInteractionColors(preset.HandleInteractionColors);
        _useDefaultHandleHoverBackground = preset.UseDefaultHandleHoverBackground;
        _useDefaultHandleClickBackground = preset.UseDefaultHandleClickBackground;
        ApplyDimensions(preset.Dimensions);
        ApplyHandleDimensions(preset.HandleDimensions);
        Label = preset.Label;
        UnlockedLabel = preset.UnlockedLabel;
        EndBackgroundColor = preset.EndBackgroundColor;
        UnlockedBackgroundColor = preset.UnlockedBackgroundColor;
        UnlockedLabelColor = preset.UnlockedLabelColor;
        UnlockedHandleBackgroundColor = preset.UnlockedHandleBackgroundColor;
        UnlockedHandleIconColor = preset.UnlockedHandleIconColor;
        UnlockedHandleBorderColor = preset.UnlockedHandleBorderColor;
        DragOptions = null;
        EnableInertia = preset.EnableInertia;
        HandleIcon = preset.HandleIcon;
        UnlockedHandleIcon = preset.UnlockedHandleIcon;
        TrailingIcon = preset.TrailingIcon;
        ApplyTypography(preset.Typography);
        Disabled = preset.Disabled;
        AriaLabel = preset.AriaLabel;
    }

    private void ApplyColors(ComponentColors style)
    {
        LabelColor = style.TextColor;
        BackgroundColor = style.BackgroundColor;
        BorderColor = style.BorderColor;
        TrailingIconColor = style.IconColor;
    }

    private void ApplyHandleColors(ComponentColors style)
    {
        HandleIconColor = style.IconColor ?? style.TextColor;
        _handleBorderColor = style.BorderColor;
        HandleBackgroundColor = style.BackgroundColor;
    }

    private void ApplyHandleInteractionColors(InteractionColors style)
    {
        HandleHoverTextColor = style.HoverTextColor;
        HandleHoverIconColor = style.HoverIconColor;
        HandleHoverBackgroundColor = style.HoverBackgroundColor;
        HandleClickTextColor = style.ClickTextColor;
        HandleClickIconColor = style.ClickIconColor;
        HandleClickBackgroundColor = style.ClickBackgroundColor;
    }

    private void ApplyDimensions(ComponentDimensions style)
    {
        Radius = style.Radius;
        Height = style.Height;
        _width = style.Width;
    }

    private void ApplyHandleDimensions(ComponentDimensions style)
    {
        HandleRadius = style.Radius;
        HandleHeight = style.Height;
    }

    private void ApplyTypography(ComponentTypography typography)
    {
        TextSize = typography.Size;
        TextWeight = typography.Weight;
        Font = typography.Font;
    }
}
