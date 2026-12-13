using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;

namespace PRLab.Application.WorkoutImport.Validation;

public static class WorkoutImportIntervalValidation
{
    public static string? GetSegmentIssue(WorkoutSegmentImportDraft segment)
    {
        var unresolvedStep = segment.Steps.FirstOrDefault(step => step.Cadence?.HasFixedIntervalInformation == true);
        if (unresolvedStep is not null)
        {
            return $"Step '{unresolvedStep.SourceText}' has unresolved fixed interval scheduling.";
        }

        if (segment.WorkMode != WorkMode.Intervals)
        {
            return segment.IntervalSeconds.HasValue || segment.IntervalScope.HasValue
                ? $"Segment '{segment.Name}' has interval properties without Intervals work mode."
                : null;
        }

        if (segment.IntervalSeconds is null or <= 0)
        {
            return $"Interval segment '{segment.Name}' requires a positive interval duration.";
        }

        if (segment.IntervalScope is not { } scope || !Enum.IsDefined(scope))
        {
            return $"Interval segment '{segment.Name}' requires a valid interval scope.";
        }

        if (segment.WorkWindowSeconds.HasValue || segment.TimeCapSeconds.HasValue)
        {
            return $"Interval segment '{segment.Name}' has an incompatible work window or time cap.";
        }

        if (scope == IntervalScope.PerBlockRepeat &&
            (segment.Steps is not
            [{
                StepKind: WorkoutStepKind.Exercise,
                ExerciseId: { } exerciseId,
                Work: { Value: > 0, SetCount: null },
                Partition: null,
                Rest: null,
                Cadence: null
            }] || exerciseId == default))
        {
            return $"Interval segment '{segment.Name}' requires one identified exercise with a positive work target and no additional set, partition, rest or cadence instructions.";
        }

        return null;
    }

    public static string? GetBlockIssue(WorkoutBlockImportDraft block)
    {
        if (!block.Segments.Any(segment => segment.WorkMode == WorkMode.Intervals &&
            segment.IntervalScope == IntervalScope.PerBlockRepeat))
        {
            return null;
        }

        if (block.RepeatCount <= 0)
        {
            return $"Interval block '{block.Name}' requires a positive repeat count.";
        }

        if (block.Segments.Count != 1 || block.RestBetweenRepeatsSeconds.HasValue)
        {
            return $"Interval block '{block.Name}' requires one segment and cannot prescribe additional rest between repeats.";
        }

        return null;
    }
}
