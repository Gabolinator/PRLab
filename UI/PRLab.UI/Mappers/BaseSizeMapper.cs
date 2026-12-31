using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class BaseSizeMapper
{
    public static string GetCssValue(BaseSize value) => value switch
    {
        BaseSize.Size0Half => "var(--size-0-5)",
        BaseSize.Size1 => "var(--size-1)",
        BaseSize.Size1Half => "var(--size-1-5)",
        BaseSize.Size2 => "var(--size-2)",
        BaseSize.Size2Half => "var(--size-2-5)",
        BaseSize.Size3 => "var(--size-3)",
        BaseSize.Size3Half => "var(--size-3-5)",
        BaseSize.Size4 => "var(--size-4)",
        BaseSize.Size5 => "var(--size-5)",
        BaseSize.Size6 => "var(--size-6)",
        BaseSize.Size7 => "var(--size-7)",
        BaseSize.Size8 => "var(--size-8)",
        BaseSize.Size9 => "var(--size-9)",
        BaseSize.Size10 => "var(--size-10)",
        BaseSize.Size11 => "var(--size-11)",
        BaseSize.Size12 => "var(--size-12)",
        BaseSize.Size13 => "var(--size-13)",
        BaseSize.Size14 => "var(--size-14)",
        BaseSize.Size16 => "var(--size-16)",
        BaseSize.Size20 => "var(--size-20)",
        BaseSize.Size24 => "var(--size-24)",
        BaseSize.Size32 => "var(--size-32)",
        BaseSize.Size36 => "var(--size-36)",
        BaseSize.Size44 => "var(--size-44)",
        BaseSize.Size56 => "var(--size-56)",
        BaseSize.Size64 => "var(--size-64)",
        BaseSize.Size88 => "var(--size-88)",
        _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Unknown BaseSize token.")
    };
}
