using PRLab.Domain;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;

namespace PRLab.ImportExport.Validation;

public static class WorkoutBlockImportValidator
{
    public static void Validate(
        WorkoutBlockImportJsonDto seedDto,
        string workoutName,
        int blockSequence)
    {
        ArgumentNullException.ThrowIfNull(seedDto);

        try
        {
            DomainGuard.NotEmptyName(
                seedDto.Name,
                nameof(seedDto.Name));

            DomainGuard.ValidOptionalId(
                seedDto.Id,
                nameof(seedDto.Id));

            ValidateSegmentSequences(seedDto);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Workout seed '{workoutName}' block '{blockSequence}' is invalid: {exception.Message}",
                exception);
        }

        ValidateSeedSpecificRules(
            seedDto,
            workoutName);
    }

    private static void ValidateSeedSpecificRules(
        WorkoutBlockImportJsonDto seedDto,
        string workoutName)
    {
        if (seedDto.Segments.Count == 0)
        {
            throw new InvalidOperationException(
                $"Workout seed '{workoutName}' block '{seedDto.Name}' must provide at least one segment.");
        }
    }

    private static void ValidateSegmentSequences(WorkoutBlockImportJsonDto seedDto)
    {
        foreach (var segmentDto in seedDto.Segments)
        {
            if (segmentDto.Sequence < 1)
            {
                throw new InvalidOperationException(
                    $"Block '{seedDto.Name}' has segment with invalid sequence '{segmentDto.Sequence}'. Sequence must be greater than zero.");
            }

            foreach (var step in segmentDto.Steps)
            {
                var overrides = step.Prescription?.ExecutionOverrides ?? [];
                if (overrides.Any(item => item.ExerciseStepSequence <= 0 || item.ExecutionDetails is null) ||
                    overrides.DistinctBy(item => item.ExerciseStepSequence).Count() != overrides.Count)
                {
                    throw new InvalidOperationException(
                        $"Execution overrides on workout step {step.Sequence} require unique positive exercise step sequences and execution details.");
                }

                var assistance = step.Prescription?.AssistanceOverrides ?? [];
                if (assistance.Any(item => item.ExerciseStepSequence <= 0 || item.Configurations is null) ||
                    assistance.DistinctBy(item => item.ExerciseStepSequence).Count() != assistance.Count)
                {
                    throw new InvalidOperationException(
                        $"Assistance overrides on workout step {step.Sequence} require unique positive exercise step sequences and a configuration list.");
                }

                foreach (var item in assistance)
                {
                    if (item.Configurations.Select(configuration => configuration.ToDomain()).Distinct().Count() != item.Configurations.Count)
                    {
                        throw new ArgumentException($"Duplicate assistance configuration on workout step {step.Sequence}.");
                    }
                }
            }
        }

        var duplicateSequences = seedDto.Segments
            .GroupBy(segment => segment.Sequence)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToList();

        if (duplicateSequences.Count > 0)
        {
            throw new InvalidOperationException(
                $"Block '{seedDto.Name}' has duplicate segment sequence(s): {string.Join(", ", duplicateSequences)}.");
        }
    }
}
