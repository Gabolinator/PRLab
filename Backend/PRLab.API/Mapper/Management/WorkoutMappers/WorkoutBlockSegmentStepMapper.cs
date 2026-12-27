using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Utilities;
using PRLab.Domain.Policies;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.API.Mapper.Management.WorkoutMappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class WorkoutBlockSegmentStepMapper
{
    public static IReadOnlyCollection<WorkoutBlockSegmentStepGetDTO> ToGetDTOs(
        IReadOnlyCollection<WorkoutBlockSegmentStep> steps)
    {
        return ToGetDTOs(
            steps,
            (LocalizationHelper.Language?)null);
    }

    public static IReadOnlyCollection<WorkoutBlockSegmentStepGetDTO> ToGetDTOs(
        IReadOnlyCollection<WorkoutBlockSegmentStep> steps,
        LocalizationHelper.Language? language, WorkIntentPrescription? segmentIntent = null)
    {
        ArgumentNullException.ThrowIfNull(steps);

        return steps
            .OrderBy(step => step.Sequence)
            .Select(step => ToGetDTO(step, language, segmentIntent))
            .ToList();
    }

    public static WorkoutBlockSegmentStepGetDTO ToGetDTO(
        WorkoutBlockSegmentStep step)
    {
        return ToGetDTO(
            step,
            (LocalizationHelper.Language?)null);
    }

    public static WorkoutBlockSegmentStepGetDTO ToGetDTO(
        WorkoutBlockSegmentStep step,
        LocalizationHelper.Language? language, WorkIntentPrescription? segmentIntent = null)
    {
        ArgumentNullException.ThrowIfNull(step);

        ValidateEntityState(step);

        var exercise = step.Exercise is null
            ? null
            : ExerciseMapper.ToGetDTO(step.Exercise, language);

        var effectiveMeasurements = step.StepKind == WorkoutStepKind.Exercise
            ? MeasurementTargetResolver.Resolve(segmentIntent, step.Exercise, step.Prescription) : [];
        var repeatMeasurements = (step.Prescription?.Partition?.RepeatDetails ?? [])
            .Select(repeat => new EffectiveRepeatMeasurementsDTO(repeat.Sequence,
                MeasurementTargetResolver.Resolve(segmentIntent, step.Exercise, step.Prescription, repeat))).ToArray();
        return MapResponse(step, exercise, effectiveMeasurements, repeatMeasurements);
    }

    private static void ValidateEntityState(
        WorkoutBlockSegmentStep step)
    {
        switch (step.StepKind)
        {
            case WorkoutStepKind.Exercise:
                if (step.ExerciseId is null)
                {
                    throw new InvalidOperationException(
                        $"Exercise step '{step.Id}' has no exercise id.");
                }

                if (step.Exercise is null)
                {
                    throw new InvalidOperationException(
                        $"Exercise step '{step.Id}' was loaded without its exercise.");
                }

                if (step.Prescription is null)
                {
                    throw new InvalidOperationException(
                        $"Exercise step '{step.Id}' has no prescription.");
                }

                break;

            case WorkoutStepKind.Rest:
                if (step.Rest is null)
                {
                    throw new InvalidOperationException(
                        $"Rest step '{step.Id}' has no rest target.");
                }

                break;

            case WorkoutStepKind.Instruction:
                if (string.IsNullOrWhiteSpace(step.Notes))
                {
                    throw new InvalidOperationException(
                        $"Instruction step '{step.Id}' has no notes.");
                }

                break;

            default:
                throw new InvalidOperationException(
                    $"Step '{step.Id}' has unsupported kind '{step.StepKind}'.");
        }
    }

    private static partial WorkoutBlockSegmentStepGetDTO MapResponse(
        WorkoutBlockSegmentStep step,
        ExerciseGetDTO? exercise, IReadOnlyList<EffectiveMeasurementTarget> effectiveMeasurements,
        IReadOnlyList<EffectiveRepeatMeasurementsDTO> effectiveRepeatMeasurements);
}
