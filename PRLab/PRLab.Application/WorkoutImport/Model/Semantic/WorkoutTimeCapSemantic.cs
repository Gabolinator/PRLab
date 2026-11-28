namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutTimeCapSemantic(WorkoutSemanticOrigin Origin, int Seconds) : WorkoutImportSemanticItem(Origin);
