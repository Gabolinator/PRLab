using PRLab.UI.Models.Enums;

namespace PRLab.UI.Models.BottomSheets;

public sealed record BottomSheetDragOptions
{
    public bool Enabled { get; init; } = true;
    public BottomSheetDragTarget Target { get; init; } = BottomSheetDragTarget.Handle;
    public bool CanDismiss { get; init; } = true;
    /// <summary>Allow the handle to remain visible when the sheet is dragged down.</summary>
    public bool CanCollapse { get; init; }
    /// <summary>Required drag travel fraction for dismissal or for changing the collapsed state.</summary>
    public double DismissDistanceFraction { get; init; } = 0.25;
    public bool EnableInertia { get; init; } = true;
    /// <summary>Inertial deceleration in rem per second squared.</summary>
    public double InertiaDeceleration { get; init; } = 70;
    /// <summary>Minimum release speed in rem per second required for projection.</summary>
    public double MinimumInertiaVelocity { get; init; } = 8;
    public int VelocitySampleWindowMilliseconds { get; init; } = 100;
}

