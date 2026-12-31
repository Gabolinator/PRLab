using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Mappers;

public static class SemanticColorMapper
{
    public static string GetCssValue(SemanticColor color) => color switch
    {
        SemanticColor.Background => "var(--semantic-background)",
        SemanticColor.Surface => "var(--semantic-surface)",
        SemanticColor.SurfaceSecondary => "var(--semantic-surface-secondary)",
        SemanticColor.Foreground => "var(--semantic-foreground)",
        SemanticColor.ForegroundMuted => "var(--semantic-foreground-muted)",
        SemanticColor.Border => "var(--semantic-border)",
        SemanticColor.Primary => "var(--semantic-primary)",
        SemanticColor.OnPrimary => "var(--semantic-on-primary)",
        SemanticColor.Warning => "var(--semantic-warning)",
        SemanticColor.OnWarning => "var(--semantic-on-warning)",
        SemanticColor.Error => "var(--semantic-error)",
        SemanticColor.OnError => "var(--semantic-on-error)",
        SemanticColor.SurfaceInverse => "var(--semantic-surface-inverse)",
        SemanticColor.ForegroundInverse => "var(--semantic-foreground-inverse)",
        SemanticColor.ForegroundInverseMuted => "var(--semantic-foreground-inverse-muted)",
        SemanticColor.SurfaceNeutral => "var(--semantic-surface-neutral)",
        SemanticColor.PrimarySubtle => "var(--semantic-primary-subtle)",
        SemanticColor.WarningSubtle => "var(--semantic-warning-subtle)",
        SemanticColor.ErrorSubtle => "var(--semantic-error-subtle)",
        SemanticColor.OnSurfaceNeutral => "var(--semantic-on-surface-neutral)",
        SemanticColor.OnPrimarySubtle => "var(--semantic-on-primary-subtle)",
        SemanticColor.ForegroundError => "var(--semantic-foreground-error)",
        SemanticColor.ForegroundInverseSecondary => "var(--semantic-foreground-inverse-secondary)",
        SemanticColor.SurfaceInverseMuted => "var(--semantic-surface-inverse-muted)",
        _ => throw new ArgumentOutOfRangeException(nameof(color), color, "Unknown color token.")
    };
}
