using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;
using PRLab.API.DTO.Management.Workout.WorkoutSegments;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management.WorkoutMappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class WorkoutBlockSegmentMapper
{
    public static IReadOnlyCollection<WorkoutBlockSegmentGetDTO> ToGetDTOs(
        IReadOnlyCollection<WorkoutBlockSegment> segments)
    {
        return ToGetDTOs(
            segments,
            (LocalizationHelper.Language?)null);
    }

    public static IReadOnlyCollection<WorkoutBlockSegmentGetDTO> ToGetDTOs(
        IReadOnlyCollection<WorkoutBlockSegment> segments,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(segments);

        return segments
            .OrderBy(segment => segment.Sequence)
            .Select(segment => ToGetDTO(segment, language))
            .ToList();
    }

    public static WorkoutBlockSegmentGetDTO ToGetDTO(
        WorkoutBlockSegment segment)
    {
        return ToGetDTO(
            segment,
            (LocalizationHelper.Language?)null);
    }

    public static WorkoutBlockSegmentGetDTO ToGetDTO(
        WorkoutBlockSegment segment,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(segment);

        return MapResponse(
            segment,
            WorkoutBlockSegmentStepMapper.ToGetDTOs(segment.Steps, language, segment.Intent));
    }

    private static partial WorkoutBlockSegmentGetDTO MapResponse(
        WorkoutBlockSegment segment,
        IReadOnlyCollection<WorkoutBlockSegmentStepGetDTO> steps);
}
