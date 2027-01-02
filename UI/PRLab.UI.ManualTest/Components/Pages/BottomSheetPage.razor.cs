using System.Collections.Immutable;
using PRLab.UI.ManualTest.Factories;
using PRLab.UI.Models.BottomSheets;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class BottomSheetPage
{
    private bool IsOpen { get; set; }
    private bool Modal { get; set; } = true;
    private bool Header { get; set; } = true;
    private bool Footer { get; set; } = true;
    private bool Overflow { get; set; }
    private bool Custom { get; set; }
    private bool OverrideColors { get; set; }
    private bool ClearBackground { get; set; }
    private bool LimitHeight { get; set; }
    private bool DragEnabled { get; set; } = true;
    private bool DragDismiss { get; set; } = true;
    private bool ShowExerciseSummary { get; set; }
    private string CollapsedHeightMode { get; set; } = "Default";
    private bool _canCollapse;
    private bool CanCollapse
    {
        get => _canCollapse;
        set
        {
            _canCollapse = value;
            if (!value && ActiveSnapPointIndex == BottomSheetSnapPointEvent.CollapsedIndex)
            {
                ActiveSnapPointIndex = null;
            }
            if (!value && DefaultSnapPointIndex == BottomSheetSnapPointEvent.CollapsedIndex)
            {
                DefaultSnapPointIndex = 1;
            }
        }
    }
    private bool BackdropDismiss { get; set; } = true;
    private bool EscapeDismiss { get; set; } = true;
    private bool VetoDismiss { get; set; }
    private bool ShowBackdrop { get; set; } = true;
    private string HeightMode { get; set; } = "Auto";
    private string _snapPointMode = "Single";
    private string SnapPointMode
    {
        get => _snapPointMode;
        set
        {
            _snapPointMode = value;
            ActiveSnapPointIndex = null;
            DefaultSnapPointIndex = 1;
        }
    }
    private int? ActiveSnapPointIndex { get; set; }
    private int DefaultSnapPointIndex { get; set; } = 1;
    private bool EnableInertia { get; set; } = true;
    private double InertiaDeceleration { get; set; } = 70;
    private double MinimumInertiaVelocity { get; set; } = 8;
    private int VelocitySampleWindowMilliseconds { get; set; } = 100;
    private BottomSheetDragEvent? LastDrag { get; set; }
    private BottomSheetSnapPointEvent? LastDestination { get; set; }
    private int DragStarts { get; set; }
    private int DragUpdates { get; set; }
    private BottomSheetDragTarget DragTarget { get; set; }
    private decimal Reps { get; set; } = 4;
    private decimal Load { get; set; } = 75;
    private bool ApplyToRemaining { get; set; }
    private string LastEvent { get; set; } = "None";
    private string LastRequest { get; set; } = "None";
    private int UnderlyingClicks { get; set; }

    private BottomSheetPreset PreviewPreset
    {
        get
        {
            var preset = Modal ? BottomSheetPreset.Modal() : CanCollapse
                ? BottomSheetPreset.Collapsible()
                : BottomSheetPreset.Persistent();
            preset = preset with
            {
                ShowBackdrop = Modal && ShowBackdrop,
                DragOptions = DragOptions,
                SnapPoints = PreviewSnapPoints,
                CollapsedHeight = PreviewCollapsedHeight,
                DefaultSnapPointIndex = PreviewSnapPoints.IsEmpty ? 0 : DefaultSnapPointIndex
            };
            return Custom ? BottomSheetPreviewFactory.Customize(preset) : preset;
        }
    }

    private BottomSheetHeight PreviewHeight => HeightMode switch
    {
        "Fixed" => BottomSheetHeight.Fixed(BaseSize.Size88),
        "Relative" => BottomSheetHeight.Relative(0.65),
        "Full" => BottomSheetHeight.Full,
        _ => BottomSheetHeight.Auto
    };

    private BottomSheetHeight? PreviewMaximumHeight => LimitHeight ? BottomSheetHeight.Relative(0.5) : null;

    private BottomSheetHeight? PreviewCollapsedHeight => CollapsedHeightMode switch
    {
        "Fixed" => BottomSheetHeight.Fixed(BaseSize.Size32),
        "Relative" => BottomSheetHeight.Relative(0.25),
        "SnapPoint" => PreviewSnapPoints.IsEmpty ? PreviewHeight : PreviewSnapPoints[0],
        "Auto" => BottomSheetHeight.Auto,
        _ => null
    };

    private ImmutableArray<BottomSheetHeight> PreviewSnapPoints => SnapPointMode switch
    {
        "Viewport" => BottomSheetPreviewFactory.ViewportSnapPoints,
        "Mixed" => BottomSheetPreviewFactory.MixedSnapPoints,
        _ => []
    };

    private IReadOnlyList<string> SnapPointLabels => SnapPointMode switch
    {
        "Viewport" => ["25%", "65%", "Full"],
        "Mixed" => ["Fixed 14 rem", "Auto", "Full"],
        _ => [HeightMode]
    };

    private ComponentColors? PreviewColors => OverrideColors
        ? new ComponentColors { BackgroundColor = SemanticColor.PrimarySubtle }
        : null;

    private IReadOnlyDictionary<string, object?> StyleOverrides => ClearBackground
        ? new Dictionary<string, object?> { ["BackgroundColor"] = null }
        : new Dictionary<string, object?>();

    private BottomSheetDragOptions DragOptions => new()
    {
        Enabled = DragEnabled,
        Target = DragTarget,
        CanDismiss = DragDismiss,
        CanCollapse = CanCollapse,
        EnableInertia = EnableInertia,
        InertiaDeceleration = InertiaDeceleration,
        MinimumInertiaVelocity = MinimumInertiaVelocity,
        VelocitySampleWindowMilliseconds = VelocitySampleWindowMilliseconds
    };

    private BottomSheetDismissOptions DismissOptions => new()
    {
        OnBackdrop = BackdropDismiss,
        OnEscape = EscapeDismiss
    };

    private void SetOpen(bool value)
    {
        IsOpen = value;
        LastEvent = value ? "Opened" : "Closed";
    }

    private void Dismiss(BottomSheetDismissRequest request)
    {
        request.Cancel = VetoDismiss;
        LastRequest = $"{request.Reason} (cancelled: {request.Cancel})";
    }

    private void Save()
    {
        SetOpen(false);
        LastEvent = "Mock set saved";
    }

    private void OpenExerciseSection(string action)
    {
        ActiveSnapPointIndex = PreviewSnapPoints.IsEmpty ? 0 : Math.Max(0, DefaultSnapPointIndex);
        LastEvent = action;
    }

    private void DragStarted(BottomSheetDragEvent value)
    {
        DragStarts++;
        LastDrag = value;
    }

    private void DragChanged(BottomSheetDragEvent value)
    {
        DragUpdates++;
        LastDrag = value;
    }

    private void SnapReached(BottomSheetSnapPointEvent value) => LastDestination = value;
}

