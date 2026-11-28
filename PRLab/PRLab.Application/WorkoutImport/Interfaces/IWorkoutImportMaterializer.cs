using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;

namespace PRLab.Application.WorkoutImport.Interfaces;

public interface IWorkoutImportMaterializer
{
    Task<WorkoutImportMaterializationResult> MaterializeAsync(
        WorkoutImportDraft draft,
        UserId? userId,
        CancellationToken ct = default);
}
