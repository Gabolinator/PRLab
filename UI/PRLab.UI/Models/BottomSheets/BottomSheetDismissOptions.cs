namespace PRLab.UI.Models.BottomSheets;

public sealed record BottomSheetDismissOptions
{
    public bool OnBackdrop { get; init; } = true;
    public bool OnEscape { get; init; } = true;
}

