using PRLab.Application.WorkoutImport.Context;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Domain.Model.Entity;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportMaterializer
{
    Task<WorkoutImportMaterializationResult> MaterializeAsync(
        WorkoutImportDraft draft,
        User user,
        WorkoutImportCatalogs catalogs,
        CancellationToken ct = default);
}
