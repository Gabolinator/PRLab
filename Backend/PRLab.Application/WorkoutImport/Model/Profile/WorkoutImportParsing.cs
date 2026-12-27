using PRLab.Application.WorkoutImport.Value.Enum;

using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed class WorkoutImportParsing
{
    public bool UseCompactRepLoadSyntax { get; init; }

    public bool? UseRepLoadSeries { get; init; }

    public bool UseZeroLoadPerSide { get; init; }

    public WorkoutInstructionKind? CompactPairRepLoadInstruction { get; init; }

    public bool UseCompactSetCadence { get; init; }

    public IReadOnlyList<string> Separators { get; init; } = [];

    public IReadOnlyList<string> IgnoredLabels { get; init; } = [];

    public IReadOnlyDictionary<string, WorkIntent> RoundPrescriptions { get; init; }
        = new Dictionary<string, WorkIntent>();

    public IReadOnlyList<string> CircuitSeparators { get; init; } = [];

    public IReadOnlyList<string> CircuitNotePrefixes { get; init; } = [];

    public WorkoutCircuitRestScope? TrailingCircuitRestScope { get; init; }

    public IReadOnlyDictionary<string, WorkoutMeasurementAlias> MeasurementAliases { get; init; }
        = new Dictionary<string, WorkoutMeasurementAlias>();


}
