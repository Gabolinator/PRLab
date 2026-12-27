using PRLab.API.DTO.Management.Exercise;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Workout;

namespace PRLab.API.DTO.Management.Workout.WorkoutBlockSegmentStep;

public sealed record WorkoutBlockSegmentStepGetDTO(
    Guid Id,
    WorkoutStepKind StepKind,
    int Sequence,
    ExerciseGetDTO? Exercise,
    WorkoutStepPrescription? Prescription,
    RestTarget? Rest,
    string? Notes,
    IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.EffectiveMeasurementTarget>? EffectiveMeasurements = null,
    IReadOnlyList<EffectiveRepeatMeasurementsDTO>? EffectiveRepeatMeasurements = null);

public sealed record EffectiveRepeatMeasurementsDTO(int Sequence,
    IReadOnlyList<PRLab.Domain.Model.Value.Prescription.Measurement.EffectiveMeasurementTarget> Measurements);
