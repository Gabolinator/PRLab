using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.Domain.Model.Value.Access;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.API.DTO.Management.Workout.WorkoutSegments;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management.WorkoutMappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class WorkoutBlockMapper
{
    public static IReadOnlyCollection<WorkoutBlockGetDTO> ToGetDTOs(
        IReadOnlyCollection<WorkoutBlock> workoutBlocks)
    {
        return ToGetDTOs(
            workoutBlocks,
            (LocalizationHelper.Language?)null);
    }

    public static IReadOnlyCollection<WorkoutBlockGetDTO> ToGetDTOs(
        IReadOnlyCollection<WorkoutBlock> workoutBlocks,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(workoutBlocks);

        return workoutBlocks
            .Select(workoutBlock => ToGetDTO(workoutBlock, language))
            .ToList();
    }

    public static WorkoutBlockGetDTO ToGetDTO(
        WorkoutBlock workoutBlock)
    {
        return ToGetDTO(
            workoutBlock,
            (LocalizationHelper.Language?)null);
    }
    
    public static WorkoutBlockGetDTO ToGetDTO(
        WorkoutBlock workoutBlock,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(workoutBlock);

        return MapResponse(
            workoutBlock,
            WorkoutBlockSegmentMapper.ToGetDTOs(workoutBlock.Segments, language));
    }
    
    public static WorkoutBlock ToEntity(WorkoutBlockPostDTO payload, User user) =>
        PRLab.Application.Features.Workout.WorkoutStructureFactory.BuildBlock(WorkoutCommandMapper.ToBlock(payload), user);

    [MapProperty(nameof(WorkoutBlock.Visibility) + "." + nameof(VisibilityInfo.Scope), nameof(WorkoutBlockGetDTO.Visibility))]
    [MapProperty(nameof(WorkoutBlock.BlockRepeatPrescription), nameof(WorkoutBlockGetDTO.RepeatPrescription))]
    private static partial WorkoutBlockGetDTO MapResponse(
        WorkoutBlock workoutBlock,
        IReadOnlyCollection<WorkoutBlockSegmentGetDTO> segments);
}
