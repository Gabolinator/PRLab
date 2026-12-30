using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class BaseWidthMapper
{
    public static string GetCssValue(BaseWidth width)
    {
        if (!Enum.IsDefined(width))
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "Unknown base width.");
        }

        return $"var(--width-{(int)width})";
    }
}
