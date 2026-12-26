using PRLab.Application.Models.Import;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

public sealed record LoadReferenceImportJsonDto
{
    public LoadReferenceKind Kind { get; init; }

    public Guid? ExerciseId { get; init; }

    public Guid? MovementId { get; init; }

    public string? Name { get; init; }
    public string? ReferenceNameKey { get; init; }

    public LoadReference ToDomain(ImportExecutionOptions options)
    {
        if (ReferenceNameKey is { Length: > 0 } key)
        {
            if (Name is not null || Kind == LoadReferenceKind.Exercise && MovementId is not null ||
                Kind == LoadReferenceKind.Movement && ExerciseId is not null)
                throw new ArgumentException("A catalog load reference cannot combine unrelated reference fields.");
            var catalogs = options.LoadReferences ?? throw new InvalidOperationException("The destination load reference catalog was not provided.");
            return Kind switch
            {
                LoadReferenceKind.Exercise => LoadReference.Exercise(catalogs.Exercises.ResolveReference(
                    ExerciseId is { } exercise ? new ExerciseId(exercise) : null, key, null, options.IgnoreReferenceIds).Id),
                LoadReferenceKind.Movement => LoadReference.Movement(catalogs.Movements.ResolveReference(
                    MovementId is { } movement ? new MovementId(movement) : null, key, null, options.IgnoreReferenceIds).Id),
                _ => throw new ArgumentException("Named load references cannot specify a catalog reference name.")
            };
        }
        if (options.IgnoreReferenceIds && Kind != LoadReferenceKind.Named)
        {
            throw new InvalidOperationException($"Load reference kind '{Kind}' requires a portable reference name when reference IDs are ignored.");
        }

        return LoadReference.New(Kind, ExerciseId is { } exerciseId ? new ExerciseId(exerciseId) : null,
            MovementId is { } movementId ? new MovementId(movementId) : null, Name);
    }

    public LoadReferenceImportJsonDto WithPortableName(LoadReferenceCatalogs catalogs) => Kind switch
    {
        LoadReferenceKind.Exercise when ExerciseId is { } id => this with { ReferenceNameKey = catalogs.Exercises.GetRequiredById(new ExerciseId(id)).NameKey },
        LoadReferenceKind.Movement when MovementId is { } id => this with { ReferenceNameKey = catalogs.Movements.GetRequiredById(new MovementId(id)).NameKey },
        _ => this
    };

    public static LoadReferenceImportJsonDto? FromLoadReference(
        LoadReference? loadReference)
    {
        if (loadReference is null)
        {
            return null;
        }

        return new LoadReferenceImportJsonDto
        {
            Kind = loadReference.Kind,
            ExerciseId = loadReference.ExerciseId?.Value,
            MovementId = loadReference.MovementId?.Value,
            Name = loadReference.Name
        };
    }
}
