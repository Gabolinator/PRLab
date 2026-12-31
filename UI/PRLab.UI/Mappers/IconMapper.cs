using PRLab.UI.Models.Enums;
using Riok.Mapperly.Abstractions;

namespace PRLab.UI.Mappers;

[Mapper]
public static partial class IconMapper
{
    public static string GetPath(IconType icon) => $"_content/PRLab.UI/icons/{GetFileName(icon)}.svg";

    public static string GetSvg(IconType icon)
    {
        var resourceName = $"PRLab.UI.Icons.{GetFileName(icon)}.svg";
        using var stream = typeof(IconMapper).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing SVG resource '{resourceName}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static string GetFileName(IconType icon)
    {
        if (!Enum.IsDefined(icon))
        {
            throw new ArgumentOutOfRangeException(nameof(icon), icon, "Unknown icon.");
        }

        return MapFileName(icon);
    }

    [MapEnum(EnumMappingStrategy.ByName, NamingStrategy = EnumNamingStrategy.KebabCase)]
    private static partial string MapFileName(IconType icon);
}

