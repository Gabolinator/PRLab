using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class TextSizeMapper
{
    public static string GetCssValue(TextSize size)
    {
        if (!Enum.IsDefined(size))
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "Unknown text size.");
        }

        return $"var(--font-size-{(int)size})";
    }
}
