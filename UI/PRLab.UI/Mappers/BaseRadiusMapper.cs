using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class BaseRadiusMapper
{
    public static string GetCssValue(BaseRadius radius)
    {
        if (!Enum.IsDefined(radius))
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "Unknown base radius.");
        }

        return $"var(--radius-{(int)radius})";
    }
}
