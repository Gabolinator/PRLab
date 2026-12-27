using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value.Prescription.Measurement;

public enum MeasurementTargetScope
{
    Segment,
    Exercise,
    Movement,
    WorkRepeat
}

public sealed record EffectiveMeasurementTarget(MeasurementTarget Target, MeasurementTargetScope Scope,
    ExerciseStepsId? ExerciseStepId = null, bool Inherited = false);
