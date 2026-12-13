using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;

namespace PRLab.Application.WorkoutImport.Model.Draft.Prescription;

public sealed record WorkoutRestImportDraft
{
    public required RestPolicy Policy { get; init; }

    public int? Seconds { get; init; }

    public int? MinimumSeconds { get; init; }

    public int? MaximumSeconds { get; init; }

    public static WorkoutRestImportDraft FromSemantic(
        WorkoutRestSemantic rest)
    {
        ArgumentNullException.ThrowIfNull(rest);

        return new WorkoutRestImportDraft
        {
            Policy = rest.Policy,
            Seconds = rest.Seconds,
            MinimumSeconds = rest.MinimumSeconds,
            MaximumSeconds = rest.MaximumSeconds
        };
    }
}
