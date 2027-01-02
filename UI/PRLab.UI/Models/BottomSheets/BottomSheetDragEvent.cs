namespace PRLab.UI.Models.BottomSheets;

/// <summary>Height and signed vertical velocity in rem, with progress from zero to one.</summary>
public sealed record BottomSheetDragEvent(double HeightRem, double Progress, double VelocityRemPerSecond);
