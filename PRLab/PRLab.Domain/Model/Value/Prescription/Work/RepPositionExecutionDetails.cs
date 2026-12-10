using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value.Prescription.Work;

public sealed record RepPositionExecutionDetails
{
    public MovementExecutionPositionId PositionId { get; private set; }
    public RepPositionExecutionIntent Intent { get; private set; }
    public int? DurationSeconds { get; private set; }

    private RepPositionExecutionDetails() { }

    public static RepPositionExecutionDetails New(
        MovementExecutionPositionId positionId,
        RepPositionExecutionIntent intent,
        int? durationSeconds = null) =>
        new(positionId, intent, durationSeconds);

    [JsonConstructor]
    private RepPositionExecutionDetails(
        MovementExecutionPositionId positionId,
        RepPositionExecutionIntent intent,
        int? durationSeconds)
    {
        DomainGuard.NotEmptyId(positionId.Value, nameof(positionId));
        if (!System.Enum.IsDefined(intent))
        {
            throw new ArgumentOutOfRangeException(nameof(intent));
        }

        if (durationSeconds is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Stationary execution requires a positive duration when specified.");
        }

        PositionId = positionId;
        Intent = intent;
        DurationSeconds = durationSeconds;
    }

    internal RepPositionExecutionDetails Copy() => this with { };
}
