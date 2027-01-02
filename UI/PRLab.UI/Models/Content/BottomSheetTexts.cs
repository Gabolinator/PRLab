using PRLab.UI.Content;

namespace PRLab.UI.Models.Content;

public sealed record BottomSheetTexts
{
    public string AriaLabel { get; init; } = UIDefaultTexts.BottomSheet.Label;
    public string DismissLabel { get; init; } = UIDefaultTexts.BottomSheet.Dismiss;
    public string CollapseLabel { get; init; } = UIDefaultTexts.BottomSheet.Collapse;
    public string ExpandLabel { get; init; } = UIDefaultTexts.BottomSheet.Expand;
}

