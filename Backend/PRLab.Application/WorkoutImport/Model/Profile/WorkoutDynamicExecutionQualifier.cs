using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed record WorkoutDynamicExecutionQualifier(
    WorkoutExecutionPhase Phase,
    RepPhaseExecutionIntent? Intent = null,
    int? DurationSeconds = null);
