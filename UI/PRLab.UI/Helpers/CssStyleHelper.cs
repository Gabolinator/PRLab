namespace PRLab.UI.Helpers;

public static class CssStyleHelper
{
    public static string Build(params (string Property, string Value)[] declarations) =>
        string.Join(" ", declarations.Select(declaration => $"{declaration.Property}: {declaration.Value};"));
}
