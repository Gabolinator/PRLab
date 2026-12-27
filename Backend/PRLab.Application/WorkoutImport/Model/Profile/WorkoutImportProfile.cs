using PRLab.Domain.Model.Value.Enum;

using PRLab.Application.WorkoutImport.Exceptions;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed class WorkoutImportProfile
{
    public required string Name { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? ContentFingerprint { get; set; }

    public MeasurementSystem PreferredMeasurementSystem { get; init; }
        = MeasurementSystem.Metric;

    public IReadOnlyList<WorkoutImportSourceProfile> SourceProfiles { get; init; }
        = [];

    public WorkoutImportAliases Aliases { get; init; }
        = new();

    public WorkoutImportParsing Parsing { get; init; }
        = new();

    public WorkoutImportExecutionProfile Execution { get; init; } = new();

    public WorkoutImportMappings Mappings { get; init; }
        = new();

    public string? InterpretationInstructions { get; init; }

    public TProfile GetRequiredSourceProfile<TProfile>()
        where TProfile : WorkoutImportSourceProfile
    {
        var matchingProfiles =
            SourceProfiles
                .OfType<TProfile>()
                .Take(2)
                .ToList();

        return matchingProfiles.Count switch
        {
            1 => matchingProfiles[0],
            0 => throw new WorkoutImportInterpretationException(
                $"Workout import profile '{Name}' does not contain a source profile of type '{typeof(TProfile).Name}'."),
            _ => throw new WorkoutImportInterpretationException(
                $"Workout import profile '{Name}' contains multiple source profiles of type '{typeof(TProfile).Name}'.")
        };
    }
}
