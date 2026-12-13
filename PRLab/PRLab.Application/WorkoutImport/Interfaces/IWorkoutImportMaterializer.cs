using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Provenance;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportMaterializer
{
    Task<WorkoutImportMaterializationResult> MaterializeAsync(
        WorkoutImportDraft draft,
        User user,
        WorkoutImportCatalogs catalogs,
        ImportProvenance provenance,
        CancellationToken ct = default);
}
