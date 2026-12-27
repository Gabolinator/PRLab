using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Domain.Model.Value.Provenance;

public sealed record ImportProvenance
{
    public ImportSourceType SourceType { get; private set; }

    public string? SourceName { get; private set; }

    public string? SourceIdentifier { get; private set; }

    public string? SourceItemIdentifier { get; private set; }

    public DateOnly? SourceItemDate { get; private set; }

    public string? ImportProfile { get; private set; }

    public string? ImportProfileFingerprint { get; private set; }

    public string? ContentFingerprint { get; private set; }

    public DateTimeOffset ImportedAt { get; private set; }

    private ImportProvenance()
    {
        // EF Core
    }

    private ImportProvenance(
        ImportSourceType sourceType,
        DateTimeOffset importedAt,
        string? sourceName,
        string? sourceIdentifier,
        string? importProfile)
    {
        if (!System.Enum.IsDefined(sourceType))
        {
            throw new ArgumentOutOfRangeException(nameof(sourceType), sourceType, "Invalid import source type.");
        }

        if (importedAt == default)
        {
            throw new ArgumentException(
                "Import timestamp must be provided.",
                nameof(importedAt));
        }

        SourceType = sourceType;
        ImportedAt = importedAt.ToUniversalTime();
        SourceName = NormalizeOptional(sourceName);
        SourceIdentifier = NormalizeOptional(sourceIdentifier);
        ImportProfile = NormalizeOptional(importProfile);
    }

    public static ImportProvenance New(
        ImportSourceType sourceType,
        DateTimeOffset importedAt,
        string? sourceName = null,
        string? sourceIdentifier = null,
        string? importProfile = null)
    {
        return new ImportProvenance(
            sourceType,
            importedAt,
            sourceName,
            sourceIdentifier,
            importProfile);
    }

    public ImportProvenance WithProfileFingerprint(string? fingerprint) =>
        this with { ImportProfileFingerprint = NormalizeOptional(fingerprint) };

    public ImportProvenance WithSourceItem(
        string? sourceItemIdentifier,
        string? contentFingerprint = null,
        DateOnly? sourceItemDate = null)
    {
        return this with
        {
            SourceItemIdentifier = NormalizeOptional(sourceItemIdentifier),
            SourceItemDate = sourceItemDate,
            ContentFingerprint = NormalizeOptional(contentFingerprint)
        };
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
