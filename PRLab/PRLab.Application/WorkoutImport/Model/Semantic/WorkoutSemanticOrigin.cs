namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutSemanticOrigin(
    WorkoutSemanticSource Source, WorkoutSemanticTarget Target, decimal Confidence = 1, int? SeriesIndex = null);
