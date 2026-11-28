using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Application.WorkoutImport.Model.Semantic;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutLoadImportDraft
{
    public required decimal Value { get; init; }

    public required LoadUnit Unit { get; init; }

    public static WorkoutLoadImportDraft FromSemantic(WorkoutLoadSemantic load) =>
        new() { Value = load.Value, Unit = load.Unit };
}
