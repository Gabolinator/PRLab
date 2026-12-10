using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.Domain.Model.Value.Prescription.Work;

public sealed record RepPhaseExecutionDetails
{
    public RepPhaseExecutionIntent? Intent { get; private set; }
    public int? DurationSeconds { get; private set; }

    private RepPhaseExecutionDetails() { }

    public static RepPhaseExecutionDetails New(RepPhaseExecutionIntent? intent = null, int? durationSeconds = null) =>
        new(intent, durationSeconds);

    [JsonConstructor]
    private RepPhaseExecutionDetails(RepPhaseExecutionIntent? intent, int? durationSeconds)
    {
        if (intent is { } value && !System.Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(intent));
        }

        if (durationSeconds is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        }

        if (intent is null && durationSeconds is null)
        {
            throw new ArgumentException("A dynamic phase requires an intent or duration.");
        }

        Intent = intent;
        DurationSeconds = durationSeconds;
    }

    internal RepPhaseExecutionDetails Copy() => this with { };
}
