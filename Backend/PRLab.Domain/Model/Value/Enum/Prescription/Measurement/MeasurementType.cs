namespace PRLab.Domain.Model.Value.Enum.Prescription.Measurement;

public enum MeasurementType
{
    Rpe = 1,
    HeartRate = 2, // beats per minute
    RepsInTheTank = 3,
    PercentMaxHeartRate = 4,
    Pace = 5, // duration per reference distance
    Watts = 6,
    CyclingCadence = 7, // revolutions per minute
    CaloriesPerHour = 8,
    Speed = 9, // meters per second
    StrokeRate = 10, // strokes per minute
    Zone = 12,
    Qualitative = 13,
    RunningCadence = 14 // steps per minute
}
