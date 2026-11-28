using PRLab.Domain.Model.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed class WorkoutImportProfile
{
    public required string Name { get; init; }

    public MeasurementSystem PreferredMeasurementSystem { get; init; }
        = MeasurementSystem.Metric;

    public IReadOnlyList<WorkoutImportSourceProfile> SourceProfiles { get; init; }
        = [];

    public WorkoutImportAliases Aliases { get; init; }
        = new();

    public WorkoutImportParsing Parsing { get; init; }
        = new();

    public WorkoutImportMappings Mappings { get; init; }
        = new();

    public string? InterpretationInstructions { get; init; }

    public TProfile GetRequiredSourceProfile<TProfile>()
        where TProfile : WorkoutImportSourceProfile
    {
        var profile = SourceProfiles
            .OfType<TProfile>()
            .SingleOrDefault();

        return profile
               ?? throw new InvalidOperationException(
                   $"Workout import profile '{Name}' does not contain " +
                   $"a source profile of type '{typeof(TProfile).Name}'.");
    }
}
