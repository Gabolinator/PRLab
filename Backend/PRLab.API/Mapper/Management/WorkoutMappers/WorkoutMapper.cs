using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Description;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.API.DTO.Management.Workout;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management.WorkoutMappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class WorkoutMapper
{
    public static IReadOnlyCollection<WorkoutGetDTO> ToGetDTOs(
        IReadOnlyCollection<Workout> workouts)
    {
        return ToGetDTOs(
            workouts,
            (LocalizationHelper.Language?)null);
    }

    public static IReadOnlyCollection<WorkoutGetDTO> ToGetDTOs(
        IReadOnlyCollection<Workout> workouts,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(workouts);

        return workouts
            .Select(workout => ToGetDTO(workout, language))
            .ToList();
    }

    public static WorkoutGetDTO ToGetDTO(Workout workout)
    {
        return ToGetDTO(
            workout,
            (LocalizationHelper.Language?)null);
    }

    public static WorkoutGetDTO ToGetDTO(
        Workout workout,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(workout);

        var blocks =
            workout.Blocks
                .OrderBy(assignment => assignment.Sequence)
                .Select(assignment => MapAssignment(
                    assignment,
                    WorkoutBlockMapper.ToGetDTO(assignment.WorkoutBlock, language)))
                .ToList();

        return MapResponse(
            workout,
            DescriptionMapper.ToGetDTO(workout.Description, language),
            blocks);
    }

    [MapProperty(nameof(Workout.Visibility) + "." + nameof(VisibilityInfo.Scope), nameof(WorkoutGetDTO.Visibility))]
    private static partial WorkoutGetDTO MapResponse(
        Workout workout,
        DescriptionGetDTO description,
        IReadOnlyList<WorkoutBlockAssignmentGetDTO> blocks);

    private static partial WorkoutBlockAssignmentGetDTO MapAssignment(
        WorkoutBlockAssignment assignment,
        WorkoutBlockGetDTO block);

    private static partial WorkoutImportProvenanceGetDTO MapProvenance(ImportProvenance provenance);
}
