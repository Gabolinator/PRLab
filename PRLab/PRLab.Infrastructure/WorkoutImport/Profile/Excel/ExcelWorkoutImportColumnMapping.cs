using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Infrastructure.WorkoutImport.Profile.Excel;

public sealed class ExcelWorkoutImportColumnMapping
{
    public int CellIndex { get; init; }

    public WorkoutImportProperty Property { get; init; }
}