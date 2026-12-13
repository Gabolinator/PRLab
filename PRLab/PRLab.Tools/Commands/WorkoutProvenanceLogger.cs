using System.Globalization;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Utilities.Interface;

namespace PRLab.Tools.Commands;

internal static class WorkoutProvenanceLogger
{
    public static void Log(IAppLogger logger, ImportProvenance? provenance)
    {
        if (!logger.Enabled || provenance is null)
        {
            return;
        }

        var fields = new[]
        {
            $"Type: {provenance.SourceType}",
            provenance.SourceName is { } sourceName ? $"Source: {sourceName}" : null,
            provenance.SourceIdentifier is { } sourceId ? $"Source ID: {sourceId}" : null,
            provenance.SourceItemIdentifier is { } itemId ? $"Item: {itemId}" : null,
            provenance.SourceItemDate is { } itemDate ? $"Source date: {itemDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}" : null,
            provenance.ImportProfile is { } profile ? $"Profile: {profile}" : null,
            provenance.ContentFingerprint is { } fingerprint ? $"SHA-256: {fingerprint}" : null,
            $"Imported: {provenance.ImportedAt.ToString("O", CultureInfo.InvariantCulture)}"
        };

        logger.Log("Workout import provenance", string.Join(" · ", fields.OfType<string>()));
    }
}
