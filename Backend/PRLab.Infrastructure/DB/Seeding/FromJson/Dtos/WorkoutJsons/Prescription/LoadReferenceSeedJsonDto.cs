using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record LoadReferenceSeedJsonDto
{
    public LoadReferenceKind Kind { get; init; }

    public Guid? ExerciseId { get; init; }

    public Guid? MovementId { get; init; }

    public string? Name { get; init; }

    public LoadReference ToDomain(bool ignoreReferenceIds)
    {
        if (ignoreReferenceIds && Kind != LoadReferenceKind.Named)
        {
            throw new InvalidOperationException($"Load reference kind '{Kind}' uses an id-based reference, but seed execution is ignoring reference ids. " +
                "Use a Named load reference in seed JSON.");
        }

        return LoadReference.New(Kind, ExerciseId is { } exerciseId ? new ExerciseId(exerciseId) : null,
            MovementId is { } movementId ? new MovementId(movementId) : null, Name);
    }

    public static LoadReferenceSeedJsonDto? FromLoadReference(
        LoadReference? loadReference)
    {
        if (loadReference is null)
        {
            return null;
        }

        return new LoadReferenceSeedJsonDto
        {
            Kind = loadReference.Kind,
            ExerciseId = loadReference.ExerciseId?.Value,
            MovementId = loadReference.MovementId?.Value,
            Name = loadReference.Name
        };
    }
}
