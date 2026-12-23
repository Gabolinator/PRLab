using System.Text.Json.Serialization;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value.Prescription.Work;

public sealed record RepExecutionDetails
{
    private readonly List<RepPositionExecutionDetails> positionExecutions = [];

    public RepPhaseExecutionDetails? Eccentric { get; private set; }
    public RepPhaseExecutionDetails? Concentric { get; private set; }
    public IReadOnlyCollection<RepPositionExecutionDetails> PositionExecutions =>
        Array.AsReadOnly(positionExecutions.OrderBy(position => position.PositionId.Value).ToArray());
    public string? Intent { get; private set; }

    private RepExecutionDetails() { }

    public static RepExecutionDetails Empty() => new();

    public static RepExecutionDetails New(
        RepPhaseExecutionDetails? eccentric = null,
        RepPhaseExecutionDetails? concentric = null,
        IEnumerable<RepPositionExecutionDetails>? positionExecutions = null,
        string? intent = null) =>
        new(eccentric, concentric, positionExecutions?.ToArray(), intent);

    [JsonConstructor]
    private RepExecutionDetails(
        RepPhaseExecutionDetails? eccentric,
        RepPhaseExecutionDetails? concentric,
        IReadOnlyCollection<RepPositionExecutionDetails>? positionExecutions,
        string? intent)
    {
        Eccentric = eccentric?.Copy();
        Concentric = concentric?.Copy();
        Intent = string.IsNullOrWhiteSpace(intent) ? null : intent.Trim();
        if (Intent?.Length > 500)
        {
            throw new ArgumentException("Execution intent must contain at most 500 characters.", nameof(intent));
        }
        var positions = new HashSet<MovementExecutionPositionId>();
        foreach (var execution in positionExecutions ?? [])
        {
            ArgumentNullException.ThrowIfNull(execution);
            if (!positions.Add(execution.PositionId))
            {
                throw new ArgumentException($"Position '{execution.PositionId}' has more than one execution prescription.", nameof(positionExecutions));
            }

            this.positionExecutions.Add(execution.Copy());
        }
    }

    public bool IsEmpty() =>
        Eccentric is null && Concentric is null && positionExecutions.Count == 0 && Intent is null;

    public void ValidateForMovement(MovementId movementId, Movement? movement)
    {
        if (positionExecutions.Count == 0)
        {
            return;
        }

        if (movement is null || movement.Id != movementId)
        {
            throw new ArgumentException($"Movement '{movementId}' with its execution positions is required to validate stationary execution.", nameof(movement));
        }

        foreach (var execution in positionExecutions)
        {
            var position = movement.GetExecutionPosition(execution.PositionId) ??
                throw new ArgumentException($"Position '{execution.PositionId}' does not belong to movement '{movement.Name}'.");
            var supported = execution.Intent == RepPositionExecutionIntent.Pause
                ? position.SupportsPause
                : position.SupportsIsometricHold;
            if (!supported)
            {
                throw new ArgumentException($"Position '{position.Name}' on movement '{movement.Name}' does not support {execution.Intent}.");
            }
        }
    }

    public bool Equals(RepExecutionDetails? other) =>
        other is not null && Eccentric == other.Eccentric && Concentric == other.Concentric &&
        Intent == other.Intent && PositionExecutions.SequenceEqual(other.PositionExecutions);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Eccentric);
        hash.Add(Concentric);
        hash.Add(Intent);
        foreach (var execution in PositionExecutions)
        {
            hash.Add(execution);
        }

        return hash.ToHashCode();
    }

    internal RepExecutionDetails Copy() => New(Eccentric, Concentric, positionExecutions, Intent);
}
