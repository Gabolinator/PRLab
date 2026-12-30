using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class BaseHeightMapper
{
    public static string GetCssValue(BaseHeight height)
    {
        if (!Enum.IsDefined(height))
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Unknown base height.");
        }

        return $"var(--height-{(int)height})";
    }
}
