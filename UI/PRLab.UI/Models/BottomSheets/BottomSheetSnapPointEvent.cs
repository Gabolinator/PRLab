namespace PRLab.UI.Models.BottomSheets;

public sealed record BottomSheetSnapPointEvent(int Index, double HeightRem)
{
    public const int CollapsedIndex = -1;
    public bool IsCollapsed => Index == CollapsedIndex;
}
