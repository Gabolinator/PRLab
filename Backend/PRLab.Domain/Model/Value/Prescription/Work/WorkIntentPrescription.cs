using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.Domain.Model.Value.Prescription.Work;

public sealed record WorkIntentPrescription
{
    public WorkIntent WorkIntent { get; private init; }

    private List<MeasurementTarget>? measurementTargets = [];
    public IReadOnlyList<MeasurementTarget> MeasurementTargets =>
        measurementTargets is { } targets ? targets.AsReadOnly() : [];

    [System.Text.Json.Serialization.JsonIgnore]
    public bool MeasurementTargetsSpecified { get; private init; }

    private WorkIntentPrescription() { }

    [System.Text.Json.Serialization.JsonConstructor]
    private WorkIntentPrescription(WorkIntent workIntent, IReadOnlyList<MeasurementTarget>? measurementTargets)
    {
        if (!System.Enum.IsDefined(workIntent))
        {
            throw new ArgumentOutOfRangeException(nameof(workIntent));
        }

        WorkIntent = workIntent;
        this.measurementTargets = MeasurementCollections.Normalize(measurementTargets);
        MeasurementTargetsSpecified = measurementTargets is not null;
    }

    public static WorkIntentPrescription New(WorkIntent intent, IReadOnlyList<MeasurementTarget>? measurementTargets = null) =>
        new(intent, measurementTargets);
    public static WorkIntentPrescription Normal() => New(WorkIntent.Normal);
    public static WorkIntentPrescription ForTime(IReadOnlyList<MeasurementTarget>? targets = null) => New(WorkIntent.ForTime, targets);
    public static WorkIntentPrescription ForQuality(IReadOnlyList<MeasurementTarget>? targets = null) => New(WorkIntent.ForQuality, targets);
    public static WorkIntentPrescription Technique(IReadOnlyList<MeasurementTarget>? targets = null) => New(WorkIntent.Technique, targets);
    public static WorkIntentPrescription Practice(IReadOnlyList<MeasurementTarget>? targets = null) => New(WorkIntent.Practice, targets);
    public static WorkIntentPrescription MaxEffort(IReadOnlyList<MeasurementTarget>? targets = null) => New(WorkIntent.MaxEffort, targets ?? [MeasurementTarget.RpeRange(9, 10)]);
    public static WorkIntentPrescription Easy() => New(WorkIntent.Normal, [MeasurementTarget.RpeRange(2, 4)]);
    public static WorkIntentPrescription Moderate() => New(WorkIntent.Normal, [MeasurementTarget.RpeRange(6, 7)]);
    public static WorkIntentPrescription Hard() => New(WorkIntent.Normal, [MeasurementTarget.RpeRange(8, 9)]);
    public static WorkIntentPrescription Zone2() => New(WorkIntent.Normal, [MeasurementTarget.Zone(2)]);

    public bool Equals(WorkIntentPrescription? other) => other is not null && WorkIntent == other.WorkIntent &&
        MeasurementTargets.SequenceEqual(other.MeasurementTargets);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(WorkIntent);
        foreach (var target in MeasurementTargets) hash.Add(target);
        return hash.ToHashCode();
    }
}
