using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Draft;

public sealed record WorkoutWorkWindowDraft(
    WorkMode Mode, int DurationSeconds, string SourceText, string? SourceReference);
