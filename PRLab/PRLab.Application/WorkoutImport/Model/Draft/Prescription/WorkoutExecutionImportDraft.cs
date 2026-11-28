namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutExecutionImportDraft
{
    public WorkoutHoldImportDraft? Hold { get; init; }

    public WorkoutPauseImportDraft? Pause { get; init; }

    public static WorkoutExecutionImportDraft? Create(WorkoutHoldImportDraft? hold, WorkoutPauseImportDraft? pause) =>
        hold is null && pause is null ? null : new WorkoutExecutionImportDraft { Hold = hold, Pause = pause };
}
