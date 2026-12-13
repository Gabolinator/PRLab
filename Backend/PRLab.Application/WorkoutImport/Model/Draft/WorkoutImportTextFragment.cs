namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutImportTextFragment(string? SourceReference, string Text)
{
    public int? SourceOffset { get; init; }
}
