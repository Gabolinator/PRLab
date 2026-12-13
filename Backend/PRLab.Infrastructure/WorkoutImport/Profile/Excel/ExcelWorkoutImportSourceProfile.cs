using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Application.WorkoutImport.Exceptions;

namespace PRLab.Infrastructure.WorkoutImport.Profile.Excel;

public sealed class ExcelWorkoutImportSourceProfile
    : WorkoutImportSourceProfile
{
    public override WorkoutImportSourceFormat Format =>
        WorkoutImportSourceFormat.Excel;

    public IReadOnlyList<ExcelWorkoutImportColumnMapping> Columns { get; init; } = [];

    public bool TryGetColumn(
        WorkoutImportProperty property,
        out int columnIndex)
    {
        if (Columns is null)
        {
            throw new WorkoutImportInterpretationException("The Excel workout import profile has a null column mapping collection.");
        }

        var matchingColumns =
            Columns
                .Where(column => column.Property == property)
                .Take(2)
                .ToList();

        if (matchingColumns.Count == 0)
        {
            columnIndex = -1;
            return false;
        }

        if (matchingColumns.Count > 1)
        {
            throw new WorkoutImportInterpretationException(
                $"Multiple Excel column mappings exist for workout import property '{property}'.");
        }

        columnIndex = matchingColumns[0].CellIndex;
        return true;
    }

    public int GetRequiredCell(
        WorkoutImportProperty property)
    {
        if (TryGetColumn(
                property,
                out var cellIndex))
        {
            return cellIndex;
        }

        throw new WorkoutImportInterpretationException(
            $"No Excel column mapping exists for workout import property " +
            $"'{property}'.");
    }
}
