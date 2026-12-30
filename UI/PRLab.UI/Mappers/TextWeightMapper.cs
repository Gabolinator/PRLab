using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class TextWeightMapper
{
    public static string GetCssValue(TextWeight weight)
    {
        if (!Enum.IsDefined(weight))
        {
            throw new ArgumentOutOfRangeException(nameof(weight), weight, "Unknown text weight.");
        }

        return $"var(--font-weight-{(int)weight})";
    }
}
