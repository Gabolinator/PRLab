using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class BaseRadiusMapper
{
    public static string GetCssValue(BaseRadius value) => value switch
    {
        BaseRadius.Radius0 => "var(--radius-0)",
        BaseRadius.Radius0Half => "var(--radius-0-5)",
        BaseRadius.Radius1 => "var(--radius-1)",
        BaseRadius.Radius1Half => "var(--radius-1-5)",
        BaseRadius.Radius2 => "var(--radius-2)",
        BaseRadius.Radius3 => "var(--radius-3)",
        BaseRadius.Radius4 => "var(--radius-4)",
        BaseRadius.Radius5 => "var(--radius-5)",
        BaseRadius.Radius6 => "var(--radius-6)",
        BaseRadius.Radius8 => "var(--radius-8)",
        BaseRadius.Full => "var(--radius-full)",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown BaseRadius token.")
    };
}
