using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Join;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;

public sealed record WorkoutBlockAssignmentImportJsonDto
{
    public Guid? Id { get; init; }

    public int Sequence { get; init; }

    public WorkoutBlockImportJsonDto Block { get; init; } = new();

    public static WorkoutBlockAssignmentImportJsonDto FromAssignment(
        WorkoutBlockAssignment assignment, EquipmentSeedCatalog? equipment = null)
    {
        ArgumentNullException.ThrowIfNull(assignment);

        return new WorkoutBlockAssignmentImportJsonDto
        {
            Id = assignment.Id.Value,
            Sequence = assignment.Sequence,
            Block = WorkoutBlockImportJsonDto.FromWorkoutBlock(assignment.WorkoutBlock, equipment)
        };
    }
}