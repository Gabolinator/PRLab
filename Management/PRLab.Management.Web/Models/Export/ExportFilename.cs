namespace PRLab.Management.Web.Models.Export;

public static class ExportFilename
{
    public static bool AreUniqueAndValid(IEnumerable<string> names, string extension)
    {
        var normalized = names.Select(name => Normalize(name, extension)).ToArray();
        return normalized.All(name => name is not null) &&
            normalized.Distinct(StringComparer.OrdinalIgnoreCase).Count() == normalized.Length;
    }

    public static string? Normalize(string? fileName, string extension)
    {
        var name = fileName?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name is "." or ".." ||
            name.IndexOfAny(['/', '\\', ':', '*', '?', '"', '<', '>', '|']) >= 0 || name.Any(char.IsControl) ||
            name.EndsWith('.') || name.EndsWith(' '))
        {
            return null;
        }

        var baseName = name.Split('.')[0].ToUpperInvariant();
        if (baseName is "CON" or "PRN" or "AUX" or "NUL" ||
            baseName.Length == 4 && (baseName.StartsWith("COM") || baseName.StartsWith("LPT")) && baseName[3] is >= '1' and <= '9')
        {
            return null;
        }

        var normalized = name.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? name : name + extension;
        return normalized.Length <= 255 ? normalized : null;
    }
}

