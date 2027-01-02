using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.BottomSheets;
using PRLab.UI.Models.Content;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class BottomSheetComponent : IAsyncDisposable
{
    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    [Parameter, EditorRequired]
    public RenderFragment ChildContent { get; set; } = default!;

    [Parameter]
    public RenderFragment? HeaderContent { get; set; }

    [Parameter]
    public RenderFragment? FooterContent { get; set; }

    /// <summary>Optional content available only while the collapsed snap point is active.</summary>
    [Parameter]
    public RenderFragment? CollapsedContent { get; set; }

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public EventCallback<bool> IsOpenChanged { get; set; }

    [Parameter]
    public EventCallback<BottomSheetDismissRequest> OnDismissRequested { get; set; }

    [Parameter]
    public BottomSheetPreset? Preset { get; set; }

    [Parameter]
    public ComponentColors? Colors { get; set; }

    /// <summary>Controls the sheet width and corner radius. Use <see cref="Height"/> for sheet height.</summary>
    [Parameter]
    public ComponentDimensions? Dimensions { get; set; }

    [Parameter]
    public ComponentColors? HandleColors { get; set; }

    [Parameter]
    public ComponentDimensions? HandleDimensions { get; set; }

    [Parameter]
    public ComponentColors? BackdropColors { get; set; }

    [Parameter]
    public double? BackdropOpacity { get; set; }

    [Parameter]
    public ColorToken? BackgroundColor { get; set; }

    [Parameter]
    public BaseSize? Padding { get; set; }

    /// <summary>Overrides the preset's content-driven, fixed, or viewport-relative height.</summary>
    [Parameter]
    public BottomSheetHeight? Height { get; set; }

    [Parameter]
    public BottomSheetHeight? MaximumHeight { get; set; }

    /// <summary>Collapsed snap point height. Null inherits the preset or fits the collapsed content.</summary>
    [Parameter]
    public BottomSheetHeight? CollapsedHeight { get; set; }

    /// <summary>An empty collection uses Height as the single expanded snap point.</summary>
    [Parameter]
    public IReadOnlyList<BottomSheetHeight>? SnapPoints { get; set; }

    [Parameter]
    public int? DefaultSnapPointIndex { get; set; }

    /// <summary>Requested snap point. Null uses the default initially; -1 is the collapsed handle.</summary>
    [Parameter]
    public int? ActiveSnapPointIndex { get; set; }

    [Parameter]
    public EventCallback<int?> ActiveSnapPointIndexChanged { get; set; }

    [Parameter]
    public EventCallback<BottomSheetDragEvent> OnDragStarted { get; set; }

    [Parameter]
    public EventCallback<BottomSheetDragEvent> OnDragChanged { get; set; }

    [Parameter]
    public EventCallback<BottomSheetSnapPointEvent> OnSnapPointReached { get; set; }

    [Parameter]
    public BottomSheetDragOptions? DragOptions { get; set; }

    [Parameter]
    public BottomSheetDismissOptions? DismissOptions { get; set; }

    [Parameter]
    public BottomSheetTexts? Texts { get; set; }

    private ElementReference _element;
    private IJSObjectReference? _module;
    private IJSObjectReference? _interaction;
    private DotNetObjectReference<BottomSheetComponent>? _reference;
    private bool _requesting;
    private bool _disposed;
    private bool _hasBackgroundOverride;

    private BottomSheetPreset EffectivePreset => Preset ?? BottomSheetPreset.Default;
    private BottomSheetDragOptions EffectiveDrag => DragOptions ?? EffectivePreset.DragOptions;
    private BottomSheetDismissOptions EffectiveDismiss => DismissOptions ?? EffectivePreset.DismissOptions;
    private BottomSheetTexts EffectiveTexts => Texts ?? EffectivePreset.Texts;
    private IReadOnlyList<BottomSheetHeight> EffectiveSnapPoints => SnapPoints ??
        (EffectivePreset.SnapPoints.IsDefault ? [] : EffectivePreset.SnapPoints);
    private int EffectiveDefaultSnapPointIndex => DefaultSnapPointIndex ??
        (SnapPoints is not null && !IsValidSnapPoint(EffectivePreset.DefaultSnapPointIndex)
            ? 0 : EffectivePreset.DefaultSnapPointIndex);
    private double EffectiveBackdropOpacity => BackdropOpacity ?? EffectivePreset.BackdropOpacity;
    private string DragTarget => EffectiveDrag.Enabled ? EffectiveDrag.Target.ToString() : "None";

    private string TokenStyle
    {
        get
        {
            var colors = Colors ?? EffectivePreset.Colors;
            var dimensions = Dimensions ?? EffectivePreset.Dimensions;
            var handleColors = HandleColors ?? EffectivePreset.HandleColors;
            var handleDimensions = HandleDimensions ?? EffectivePreset.HandleDimensions;
            var backdrop = BackdropColors ?? EffectivePreset.BackdropColors;
            var maximumHeight = MaximumHeight ?? EffectivePreset.MaximumHeight;
            var collapsedHeight = CollapsedHeight ?? EffectivePreset.CollapsedHeight;
            var collapsedHeightCss = collapsedHeight?.CssValue ?? (CollapsedContent is null
                ? "var(--sheet-handle-only-height)" : BottomSheetHeight.Auto.CssValue);
            if (maximumHeight == BottomSheetHeight.Auto)
            {
                maximumHeight = BottomSheetHeight.Full;
            }

            return CssStyleHelper.Build(
                ("--sheet-background", ColorTokenMapper.GetCssValueOrDefault(_hasBackgroundOverride ? BackgroundColor : colors.BackgroundColor)),
                ("--sheet-foreground", ColorTokenMapper.GetCssValue(colors.TextColor)),
                ("--sheet-border", ColorTokenMapper.GetCssValueOrDefault(colors.BorderColor)),
                ("--sheet-radius", BaseRadiusMapper.GetCssValue(dimensions.Radius)),
                ("--sheet-width", dimensions.Width is { } width ? BaseSizeMapper.GetCssValue(width) : "100%"),
                ("--sheet-height", (Height ?? EffectivePreset.Height).CssValue),
                ("--sheet-max-height", maximumHeight.CssValue),
                ("--sheet-collapsed-height", collapsedHeightCss),
                ("--sheet-padding", BaseSizeMapper.GetCssValue(Padding ?? EffectivePreset.Padding)),
                ("--sheet-handle-color", ColorTokenMapper.GetCssValueOrDefault(handleColors.BackgroundColor)),
                ("--sheet-handle-border", ColorTokenMapper.GetCssValueOrDefault(handleColors.BorderColor)),
                ("--sheet-handle-width", BaseSizeMapper.GetCssValue(handleDimensions.Width ?? BaseSize.Size10)),
                ("--sheet-handle-height", BaseSizeMapper.GetCssValue(handleDimensions.Height)),
                ("--sheet-handle-radius", BaseRadiusMapper.GetCssValue(handleDimensions.Radius)),
                ("--sheet-backdrop", ColorTokenMapper.GetCssValueOrDefault(backdrop.BackgroundColor)),
                ("--sheet-backdrop-opacity", (EffectiveBackdropOpacity * 100).ToString(CultureInfo.InvariantCulture) + "%"));
        }
    }

    public override Task SetParametersAsync(ParameterView parameters)
    {
        _hasBackgroundOverride = parameters.TryGetValue<ColorToken?>(nameof(BackgroundColor), out _);
        return base.SetParametersAsync(parameters);
    }

    [JSInvokable]
    public async Task RequestDismissAsync(BottomSheetDismissReason reason)
    {
        if (!IsOpen || _requesting || _disposed || !CanDismiss(reason))
        {
            return;
        }

        _requesting = true;
        try
        {
            var request = new BottomSheetDismissRequest(reason);
            await OnDismissRequested.InvokeAsync(request);
            if (!request.Cancel && IsOpen && !_disposed)
            {
                await IsOpenChanged.InvokeAsync(false);
            }
        }
        finally
        {
            _requesting = false;
        }
    }

    [JSInvokable]
    public Task NotifyDragStartedAsync(double height, double progress, double velocity) => IsOpen && !_disposed
        ? OnDragStarted.InvokeAsync(new BottomSheetDragEvent(height, progress, velocity)) : Task.CompletedTask;

    [JSInvokable]
    public Task NotifyDragChangedAsync(double height, double progress, double velocity) => IsOpen && !_disposed
        ? OnDragChanged.InvokeAsync(new BottomSheetDragEvent(height, progress, velocity)) : Task.CompletedTask;

    [JSInvokable]
    public Task NotifySnapPointSelectedAsync(int index) => IsOpen && !_disposed && IsValidSnapPoint(index)
        ? ActiveSnapPointIndexChanged.InvokeAsync(index) : Task.CompletedTask;

    [JSInvokable]
    public Task NotifySnapPointReachedAsync(int index, double height) => IsOpen && !_disposed && IsValidSnapPoint(index)
        ? OnSnapPointReached.InvokeAsync(new BottomSheetSnapPointEvent(index, height)) : Task.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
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

    protected override void OnParametersSet()
    {
        var fraction = EffectiveDrag.DismissDistanceFraction;
        if (!double.IsFinite(fraction) || fraction <= 0 || fraction > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(DragOptions));
        }

        var drag = EffectiveDrag;
        if (!double.IsFinite(drag.InertiaDeceleration) || drag.InertiaDeceleration <= 0 ||
            !double.IsFinite(drag.MinimumInertiaVelocity) || drag.MinimumInertiaVelocity < 0 ||
            drag.VelocitySampleWindowMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(DragOptions), "Inertia settings must be finite and valid.");
        }

        if (EffectiveSnapPoints.Any(point => point is null))
        {
            throw new ArgumentException("Snap points cannot contain null heights.", nameof(SnapPoints));
        }
        if (!IsValidSnapPoint(EffectiveDefaultSnapPointIndex))
        {
            throw new ArgumentOutOfRangeException(nameof(DefaultSnapPointIndex));
        }
        if (ActiveSnapPointIndex is { } index && !IsValidSnapPoint(index))
        {
            throw new ArgumentOutOfRangeException(nameof(ActiveSnapPointIndex));
        }

        if (!double.IsFinite(EffectiveBackdropOpacity) || EffectiveBackdropOpacity < 0 || EffectiveBackdropOpacity > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(BackdropOpacity));
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var module = await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./_content/PRLab.UI/js/bottomSheet.js");
            if (_disposed)
            {
                await module.DisposeAsync();
                return;
            }
            var reference = DotNetObjectReference.Create(this);
            try
            {
                var interaction = await module.InvokeAsync<IJSObjectReference>("attach", _element, reference);
                if (_disposed)
                {
                    await interaction.InvokeVoidAsync("dispose");
                    await interaction.DisposeAsync();
                    await module.DisposeAsync();
                    reference.Dispose();
                    return;
                }

                _module = module;
                _interaction = interaction;
                _reference = reference;
            }
            catch
            {
                reference.Dispose();
                await module.DisposeAsync();
                throw;
            }
        }
        if (_interaction is not null && !_disposed)
        {
            await _interaction.InvokeVoidAsync("sync", IsOpen, EffectivePreset.IsModal,
                EffectiveDrag.CanDismiss, EffectiveDrag.DismissDistanceFraction, new
                {
                    SnapPoints = EffectiveSnapPoints.Select(point => point.CssValue).ToArray(),
                    DefaultIndex = EffectiveDefaultSnapPointIndex,
                    ActiveIndex = ActiveSnapPointIndex,
                    EffectiveDrag.EnableInertia,
                    EffectiveDrag.InertiaDeceleration,
                    EffectiveDrag.MinimumInertiaVelocity,
                    EffectiveDrag.VelocitySampleWindowMilliseconds,
                    ReportDragStarted = OnDragStarted.HasDelegate,
                    ReportDragChanged = OnDragChanged.HasDelegate,
                    ReportSelected = ActiveSnapPointIndexChanged.HasDelegate,
                    ReportReached = OnSnapPointReached.HasDelegate
                });
        }
    }

    private bool IsValidSnapPoint(int index) => index == BottomSheetSnapPointEvent.CollapsedIndex
        ? EffectiveDrag.CanCollapse
        : index >= 0 && index < Math.Max(1, EffectiveSnapPoints.Count);

    private bool CanDismiss(BottomSheetDismissReason reason) => reason switch
    {
        BottomSheetDismissReason.Handle => true,
        BottomSheetDismissReason.Backdrop => EffectivePreset.IsModal && EffectiveDismiss.OnBackdrop,
        BottomSheetDismissReason.Escape => EffectiveDismiss.OnEscape,
        BottomSheetDismissReason.Drag => EffectiveDrag.Enabled && EffectiveDrag.CanDismiss,
        _ => false
    };
}

