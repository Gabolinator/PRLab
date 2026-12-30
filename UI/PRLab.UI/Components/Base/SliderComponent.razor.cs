using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.Components.Base;

public partial class SliderComponent : IAsyncDisposable
{
    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    [Parameter]
    public SliderPreset? Preset { get; set; }

    [Parameter]
    public string? Label { get; set; } = SliderPreset.Default.Label;

    [Parameter]
    public BaseColor? BackgroundColor { get; set; } = SliderPreset.Default.BackgroundColor;

    [Parameter]
    public BaseColor? EndBackgroundColor { get; set; }

    [Parameter]
    public BaseColor? BorderColor { get; set; }

    [Parameter]
    public BaseColor LabelColor { get; set; } = SliderPreset.Default.LabelColor;

    [Parameter]
    public BaseColor? HandleBackgroundColor { get; set; } = SliderPreset.Default.HandleBackgroundColor;

    [Parameter]
    public BaseColor HandleIconColor { get; set; } = SliderPreset.Default.HandleIconColor;

    [Parameter]
    public BaseColor? HandleHoverTextColor { get; set; } = SliderPreset.Default.HandleHoverTextColor;

    [Parameter]
    public BaseColor? HandleHoverIconColor { get; set; } = SliderPreset.Default.HandleHoverIconColor;

    [Parameter]
    public BaseColor? HandleHoverBackgroundColor { get; set; } = SliderPreset.Default.HandleHoverBackgroundColor;

    [Parameter]
    public BaseColor? HandleClickTextColor { get; set; } = SliderPreset.Default.HandleClickTextColor;

    [Parameter]
    public BaseColor? HandleClickIconColor { get; set; } = SliderPreset.Default.HandleClickIconColor;

    [Parameter]
    public BaseColor? HandleClickBackgroundColor { get; set; } = SliderPreset.Default.HandleClickBackgroundColor;

    [Parameter]
    public Icon? HandleIcon { get; set; } = SliderPreset.Default.HandleIcon;

    [Parameter]
    public Icon? TrailingIcon { get; set; }

    [Parameter]
    public BaseColor? TrailingIconColor { get; set; }

    [Parameter]
    public BaseHeight Height { get; set; } = SliderPreset.Default.Height;

    [Parameter]
    public BaseHeight HandleHeight { get; set; } = SliderPreset.Default.HandleHeight;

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

    private ElementReference _sliderElement;
    private IJSObjectReference? _module;
    private IJSObjectReference? _interaction;
    private DotNetObjectReference<SliderComponent>? _reference;
    private bool _completing;

    private string AccessibleLabel => AriaLabel ?? Label ?? SliderPreset.Default.Label!;

    private string TokenStyle => CssStyleHelper.Build(
        ("--slider-background", BaseColorMapper.GetCssValueOrDefault(BackgroundColor)),
        ("--slider-end-background", BaseColorMapper.GetCssValueOrDefault(EndBackgroundColor, "var(--slider-background)")),
        ("--slider-border", BaseColorMapper.GetCssValueOrDefault(BorderColor)),
        ("--slider-height", BaseHeightMapper.GetCssValue(Height)),
        ("--slider-handle-size", BaseHeightMapper.GetCssValue(HandleHeight)),
        ("--slider-radius", BaseRadiusMapper.GetCssValue(Radius)));

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (parameters.TryGetValue<SliderPreset?>(nameof(Preset), out var preset))
        {
            ApplyPreset(preset ?? SliderPreset.Default);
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

    private void ApplyPreset(SliderPreset preset)
    {
        Label = preset.Label;
        BackgroundColor = preset.BackgroundColor;
        EndBackgroundColor = preset.EndBackgroundColor;
        BorderColor = preset.BorderColor;
        LabelColor = preset.LabelColor;
        HandleBackgroundColor = preset.HandleBackgroundColor;
        HandleIconColor = preset.HandleIconColor;
        HandleHoverTextColor = preset.HandleHoverTextColor;
        HandleHoverIconColor = preset.HandleHoverIconColor;
        HandleHoverBackgroundColor = preset.HandleHoverBackgroundColor;
        HandleClickTextColor = preset.HandleClickTextColor;
        HandleClickIconColor = preset.HandleClickIconColor;
        HandleClickBackgroundColor = preset.HandleClickBackgroundColor;
        HandleIcon = preset.HandleIcon;
        TrailingIcon = preset.TrailingIcon;
        TrailingIconColor = preset.TrailingIconColor;
        Height = preset.Height;
        HandleHeight = preset.HandleHeight;
        Radius = preset.Radius;
        HandleRadius = preset.HandleRadius;
        TextSize = preset.TextSize;
        TextWeight = preset.TextWeight;
        Font = preset.Font;
        Disabled = preset.Disabled;
        AriaLabel = preset.AriaLabel;
    }
}
