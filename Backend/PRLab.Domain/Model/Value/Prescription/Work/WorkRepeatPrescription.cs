using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;

namespace PRLab.Domain.Model.Value.Prescription.Work;

public sealed record WorkRepeatPrescription
{
    public int Sequence { get; init; }

    public WorkTarget? WorkTarget { get; init; }

    public LoadTarget? LoadTarget { get; init; }

    private List<MeasurementOverride>? measurementOverrides = [];
    public IReadOnlyList<MeasurementOverride> MeasurementOverrides => measurementOverrides?.AsReadOnly() ?? (IReadOnlyList<MeasurementOverride>)[];
    [System.Text.Json.Serialization.JsonIgnore]
    public bool MeasurementOverridesSpecified { get; private init; }

    public RestTarget? RestAfterRepeat { get; init; }

    public string? Notes { get; init; }

    private WorkRepeatPrescription()
    {
        // EF Core
    }

    [System.Text.Json.Serialization.JsonConstructor]
    private WorkRepeatPrescription(
        int sequence,
        WorkTarget? workTarget,
        LoadTarget? loadTarget,
        IReadOnlyList<MeasurementOverride>? measurementOverrides,
        RestTarget? restAfterRepeat,
        string? notes)
    {
        if (sequence < 1)
        {
            throw new ArgumentException("Repeat sequence must be greater than zero.", nameof(sequence));
        }

        if (workTarget is null &&
            loadTarget is null &&
            (measurementOverrides is null || measurementOverrides.Count == 0) &&
            restAfterRepeat is null &&
            string.IsNullOrWhiteSpace(notes))
        {
            throw new ArgumentException("Repeat detail must define at least one prescription value.");
        }

        Sequence = sequence;
        WorkTarget = workTarget;
        LoadTarget = loadTarget;
        this.measurementOverrides = MeasurementCollections.NormalizeOverrides(measurementOverrides);
        MeasurementOverridesSpecified = measurementOverrides is not null;
        RestAfterRepeat = restAfterRepeat;
        Notes = string.IsNullOrWhiteSpace(notes)
            ? null
            : notes.Trim();
    }

    public bool Equals(WorkRepeatPrescription? other) => other is not null && Sequence == other.Sequence && WorkTarget == other.WorkTarget && LoadTarget == other.LoadTarget && RestAfterRepeat == other.RestAfterRepeat && Notes == other.Notes && MeasurementOverrides.SequenceEqual(other.MeasurementOverrides);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Sequence); hash.Add(WorkTarget); hash.Add(LoadTarget); hash.Add(RestAfterRepeat); hash.Add(Notes);
        foreach (var item in MeasurementOverrides) hash.Add(item);
        return hash.ToHashCode();
    }

    public static WorkRepeatPrescription New(
        int sequence,
        WorkTarget? workTarget = null,
        LoadTarget? loadTarget = null,
        IReadOnlyList<MeasurementOverride>? measurementOverrides = null,
        RestTarget? restAfterRepeat = null,
        string? notes = null)
    {
        return new WorkRepeatPrescription(
            sequence,
            workTarget,
            loadTarget,
            measurementOverrides,
            restAfterRepeat,
            notes);
    }
}
