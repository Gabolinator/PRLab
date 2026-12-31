using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class PaletteColorMapper
{
    public static string GetCssValue(PaletteColor color) => color switch
    {
        PaletteColor.Primary100 => "var(--palette-primary-100)",
        PaletteColor.Primary500 => "var(--palette-primary-500)",
        PaletteColor.Neutral50 => "var(--palette-neutral-50)",
        PaletteColor.Neutral100 => "var(--palette-neutral-100)",
        PaletteColor.Neutral150 => "var(--palette-neutral-150)",
        PaletteColor.Neutral200 => "var(--palette-neutral-200)",
        PaletteColor.Neutral250 => "var(--palette-neutral-250)",
        PaletteColor.Neutral300 => "var(--palette-neutral-300)",
        PaletteColor.Neutral350 => "var(--palette-neutral-350)",
        PaletteColor.Neutral400 => "var(--palette-neutral-400)",
        PaletteColor.Neutral450 => "var(--palette-neutral-450)",
        PaletteColor.Neutral500 => "var(--palette-neutral-500)",
        PaletteColor.Neutral600 => "var(--palette-neutral-600)",
        PaletteColor.Neutral700 => "var(--palette-neutral-700)",
        PaletteColor.Neutral800 => "var(--palette-neutral-800)",
        PaletteColor.Neutral850 => "var(--palette-neutral-850)",
        PaletteColor.Neutral900 => "var(--palette-neutral-900)",
        PaletteColor.Neutral950 => "var(--palette-neutral-950)",
        PaletteColor.Slate50 => "var(--palette-slate-50)",
        PaletteColor.Slate400 => "var(--palette-slate-400)",
        PaletteColor.Slate800 => "var(--palette-slate-800)",
        PaletteColor.Slate900 => "var(--palette-slate-900)",
        PaletteColor.Slate950 => "var(--palette-slate-950)",
        PaletteColor.Purple500 => "var(--palette-purple-500)",
        PaletteColor.Purple950 => "var(--palette-purple-950)",
        PaletteColor.Amber100 => "var(--palette-amber-100)",
        PaletteColor.Amber500 => "var(--palette-amber-500)",
        PaletteColor.Amber900 => "var(--palette-amber-900)",
        PaletteColor.Amber950 => "var(--palette-amber-950)",
        PaletteColor.Red100 => "var(--palette-red-100)",
        PaletteColor.Red500 => "var(--palette-red-500)",
        PaletteColor.Red950 => "var(--palette-red-950)",
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, "Unknown color token.")
    };
}
