using System.Text.Json.Serialization;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

[JsonDerivedType(typeof(WorkoutDynamicExecutionSemantic), "dynamic")]
[JsonDerivedType(typeof(WorkoutStationaryExecutionSemantic), "stationary")]
public abstract record WorkoutExecutionCueSemantic(
    WorkoutSemanticOrigin Origin,
    WorkoutExecutionScope Scope) : WorkoutImportSemanticItem(Origin);

public sealed record WorkoutDynamicExecutionSemantic(
    WorkoutSemanticOrigin Origin,
    WorkoutExecutionScope Scope,
    WorkoutExecutionPhase Phase,
    RepPhaseExecutionIntent? Intent,
    int? DurationSeconds = null,
    bool HasExplicitDuration = false) : WorkoutExecutionCueSemantic(Origin, Scope);

public sealed record WorkoutStationaryExecutionSemantic(
    WorkoutSemanticOrigin Origin,
    WorkoutExecutionScope Scope,
    RepPositionExecutionIntent Intent,
    string? Position,
    int? DurationSeconds,
    bool HasExplicitDuration) : WorkoutExecutionCueSemantic(Origin, Scope);
