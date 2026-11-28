using System.Text.Json.Serialization;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

[JsonDerivedType(typeof(WorkoutExerciseSemanticTarget), "exercise")]
[JsonDerivedType(typeof(WorkoutScopeSemanticTarget), "scope")]
public abstract record WorkoutSemanticTarget;
