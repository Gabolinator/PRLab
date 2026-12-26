using System.Text.Json;

namespace PRLab.ImportExport.Import;

internal static class WorkoutImportComparison
{
    public static bool Same<T>(T before, T after) => SameElement(
        JsonSerializer.SerializeToElement(before), JsonSerializer.SerializeToElement(after));

    private static bool SameElement(JsonElement before, JsonElement after)
    {
        if (before.ValueKind != after.ValueKind) return false;
        switch (before.ValueKind)
        {
            case JsonValueKind.Number:
                // Database decimal scales can differ (5 versus 5.0) without changing the prescription.
                return before.GetDecimal() == after.GetDecimal();
            case JsonValueKind.Object:
                var properties = before.EnumerateObject().ToArray();
                return properties.Length == after.EnumerateObject().Count() && properties.All(property =>
                    after.TryGetProperty(property.Name, out var value) && SameElement(property.Value, value));
            case JsonValueKind.Array:
                return before.GetArrayLength() == after.GetArrayLength() &&
                    before.EnumerateArray().Zip(after.EnumerateArray()).All(pair => SameElement(pair.First, pair.Second));
            case JsonValueKind.String:
                return before.GetString() == after.GetString();
            default:
                return before.GetRawText() == after.GetRawText();
        }
    }
}
