namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed record WorkoutImportExecutionProfile
{
    public bool UseMovementDefaultForPerRepetitionHolds { get; init; }

    public IReadOnlyDictionary<string, WorkoutDynamicExecutionQualifier> DynamicQualifiers { get; init; } =
        new Dictionary<string, WorkoutDynamicExecutionQualifier>();

    public IReadOnlyDictionary<string, WorkoutStationaryExecutionQualifier> StationaryQualifiers { get; init; } =
        new Dictionary<string, WorkoutStationaryExecutionQualifier>();

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> PositionMappings { get; init; } =
        new Dictionary<string, IReadOnlyDictionary<string, string>>();
}
