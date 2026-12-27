using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.API.DTO.Management.Exercise.Relation;

using PRLab.Domain.Model.Value;

public sealed record ExerciseStepPutDTO
{
    public Guid? Id { get; init; }

    public IReadOnlyList<EquipmentConfigurationDTO>? EquipmentConfigurations { get; init; }
    public IReadOnlyList<AssistanceConfiguration>? AssistanceConfigurations { get; init; }

    public required Guid MovementId { get; init; }

    public required int Sequence { get; init; }

    public required WorkTargetPutDTO Target { get; init; }
    private LateralityExecution? sideExecution;
    public LateralityExecution? SideExecution
    {
        get => sideExecution;
        init
        {
            sideExecution = value;
            WasSideExecutionProvided = true;
        }
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool WasSideExecutionProvided { get; private set; }

    public IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.MeasurementTarget>? MeasurementTargets { get; init; }

    public LoadTargetPutDTO? LoadTarget { get; init; }

    public RestTargetPutDTO? RestBetweenReps { get; init; }

    public RestTargetPutDTO? TransitionAfterStep { get; init; }

    private RepExecutionDetailsDTO? executionDetails;

    public RepExecutionDetailsDTO? ExecutionDetails
    {
        get => executionDetails;
        init
        {
            executionDetails = value;
            WasExecutionDetailsProvided = true;
        }
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool WasExecutionDetailsProvided { get; private set; }
}
