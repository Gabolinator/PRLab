namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutImportDraft
{
    public string? Name { get; init; }

    public string? Description { get; init; }

    public DateTime Date { get; init; }

    public string? SourceItemIdentifier { get; init; }

    public DateOnly? SourceItemDate { get; init; }

    public string? ContentFingerprint { get; init; }

    public IReadOnlyList<WorkoutBlockImportDraft> Blocks { get; init; } = [];

    public IReadOnlyList<WorkoutImportRowDraft> Rows { get; init; } = [];

    public IReadOnlyList<WorkoutImportWarning> Warnings { get; init; } = [];

    public string? SourceReference { get; init; }
}
