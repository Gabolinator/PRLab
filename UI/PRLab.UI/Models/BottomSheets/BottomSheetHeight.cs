using System.Globalization;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.BottomSheets;

public sealed record BottomSheetHeight
{
    private BottomSheetHeight(string cssValue) => CssValue = cssValue;

    public string CssValue { get; }
    public static BottomSheetHeight Auto { get; } = new("auto");
    public static BottomSheetHeight Full { get; } = Relative(1);

    public static BottomSheetHeight Fixed(BaseSize size) => new(BaseSizeMapper.GetCssValue(size));

    public static BottomSheetHeight Relative(double fraction)
    {
        if (!double.IsFinite(fraction) || fraction <= 0 || fraction > 1)
        {
            throw new ArgumentOutOfRangeException(nameof(fraction));
        }

        return new($"calc(var(--sheet-available-height) * {fraction.ToString(CultureInfo.InvariantCulture)})");
    }
}

