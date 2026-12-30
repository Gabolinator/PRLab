using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class BaseColorMapper
{
    public static string GetCssValue(BaseColor color) => color switch
    {
        BaseColor.Background => "var(--color-bg)",
        BaseColor.Surface => "var(--color-surface)",
        BaseColor.Secondary => "var(--color-secondary)",
        BaseColor.Text => "var(--color-text)",
        BaseColor.Muted => "var(--color-muted)",
        BaseColor.Accent => "var(--color-accent)",
        BaseColor.OnAccent => "var(--color-on-accent)",
        BaseColor.Timer => "var(--color-timer)",
        BaseColor.TimerText => "var(--color-timer-text)",
        BaseColor.TimerMuted => "var(--color-timer-muted)",
        BaseColor.ActionNeutral => "var(--color-action-neutral)",
        BaseColor.ActionCaution => "var(--color-action-caution)",
        BaseColor.ActionDestructive => "var(--color-action-destructive)",
        BaseColor.Divider => "var(--color-divider)",
        BaseColor.AccentTint50 => "var(--color-accent-tint-50)",
        BaseColor.CautionTint50 => "var(--color-caution-tint-50)",
        BaseColor.DestructiveTint50 => "var(--color-destructive-tint-50)",
        BaseColor.OnActionDestructive => "var(--color-slider-destructive-text)",
        BaseColor.SliderResumeHandle => "var(--color-slider-resume-handle)",
        BaseColor.SliderCautionHandle => "var(--color-slider-caution-handle)",
        BaseColor.SliderCautionText => "var(--color-slider-caution-text)",
        BaseColor.SliderDisabledTrack => "var(--color-slider-disabled-track)",
        BaseColor.SliderDisabledHandle => "var(--color-slider-disabled-handle)",
        BaseColor.SliderDisabledIcon => "var(--color-slider-disabled-icon)",
        BaseColor.SliderDisabledText => "var(--color-slider-disabled-text)",
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, "Unknown base color.")
    };

    public static string GetCssValueOrDefault(BaseColor? color, string fallback = "transparent") =>
        color is { } value ? GetCssValue(value) : fallback;
}
