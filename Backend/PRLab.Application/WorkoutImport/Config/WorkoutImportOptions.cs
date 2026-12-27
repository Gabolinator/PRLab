namespace PRLab.Application.WorkoutImport.Config;

public sealed class WorkoutImportOptions
{
    public const string SectionName = "WorkoutImport";

    public string ProfileDirectory { get; init; }
        = "WorkoutImport/Profiles";

    public string? DefaultProfile { get; init; }
    public long MaxWorkbookBytes { get; init; } = 20 * 1024 * 1024;
    public long MaxProfileBytes { get; init; } = 1024 * 1024;
}
