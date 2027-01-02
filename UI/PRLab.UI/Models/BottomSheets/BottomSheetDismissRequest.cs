using PRLab.UI.Models.Enums;

namespace PRLab.UI.Models.BottomSheets;

public sealed class BottomSheetDismissRequest(BottomSheetDismissReason reason)
{
    public BottomSheetDismissReason Reason { get; } = reason;
    /// <summary>Set to true to keep the sheet open after this request.</summary>
    public bool Cancel { get; set; }
}

