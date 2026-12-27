using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Reference;

namespace PRLab.Application.WorkoutImport.Context;

public sealed record WorkoutImportContext
{
    public required UserId UserId { get; init; }

    public required WorkoutImportProfile Profile { get; init; }
    public IReadOnlyList<string> UnresolvedCatalogMappings { get; init; } = [];

    public IReadOnlyList<WorkoutImportExerciseReference> Exercises { get; init; } = [];

    public IReadOnlyList<WorkoutImportEquipmentReference> Equipment { get; init; } = [];
    
    public required WorkoutImportCatalogs Catalogs { get; init; }
}
