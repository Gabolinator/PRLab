using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed record WorkoutMeasurementAlias(MeasurementType Type, decimal Scale = 1, decimal Divisor = 1);
