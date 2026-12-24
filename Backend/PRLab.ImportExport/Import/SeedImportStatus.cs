namespace PRLab.ImportExport.Import;

/// <summary>Expected operation for a preview, or the actual outcome of a manual import.</summary>
public enum SeedImportStatus
{
    Create,
    Update,
    Unchanged,
    Ignored,
    Invalid,
    Conflict,
    NotSelected,
    NotExecuted,
    OutcomeUnknown
}
