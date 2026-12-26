using PRLab.Application.Models.Import;
using PRLab.ImportExport.FromJson.Dtos.Exercise;

namespace PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;

internal static class PortableLoadReferences
{
    public static ExerciseImportJsonDto AddNames(ExerciseImportJsonDto dto, LoadReferenceCatalogs catalogs) => dto with
    {
        Steps = dto.Steps.Select(step => step with
        {
            LoadTarget = step.LoadTarget is { } target ? target with { LoadReference = target.LoadReference?.WithPortableName(catalogs) } : null
        }).ToArray()
    };

    public static WorkoutImportJsonDto AddNames(WorkoutImportJsonDto dto, LoadReferenceCatalogs catalogs) => dto with
    {
        Blocks = dto.Blocks.Select(assignment => assignment with
        {
            Block = assignment.Block with
            {
                Segments = assignment.Block.Segments.Select(segment => segment with
                {
                    Steps = segment.Steps.Select(step => step with { Prescription = AddNames(step.Prescription, catalogs) }).ToArray()
                }).ToArray()
            }
        }).ToArray()
    };

    private static WorkoutStepPrescriptionImportJsonDto? AddNames(WorkoutStepPrescriptionImportJsonDto? prescription, LoadReferenceCatalogs catalogs) =>
        prescription is null ? null : prescription with
        {
            LoadTarget = AddName(prescription.LoadTarget, catalogs),
            Partition = prescription.Partition is { } partition ? partition with
            {
                RepeatDetails = partition.RepeatDetails.Select(repeat => repeat with { LoadTarget = AddName(repeat.LoadTarget, catalogs) }).ToArray()
            } : null
        };

    private static LoadTargetImportJsonDto? AddName(LoadTargetImportJsonDto? target, LoadReferenceCatalogs catalogs) =>
        target is null ? null : target with { LoadReference = target.LoadReference?.WithPortableName(catalogs) };
}
