using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutTechniqueSemantic(WorkoutSemanticOrigin Origin, string Technique)
    : WorkoutImportSemanticItem(Origin)
{
    public MovementTechnique? RequiredTechnique { get; } = ParseTechnique(Technique);

    public static MovementTechnique? ParseTechnique(string value) =>
        System.Enum.TryParse<MovementTechnique>(value, ignoreCase: true, out var technique) &&
        string.Equals(technique.ToString(), value.Trim(), StringComparison.OrdinalIgnoreCase)
            ? technique
            : null;
}
