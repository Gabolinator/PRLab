using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.Exercise;

public sealed record ExerciseSummaryDTO(
    ExerciseId Id,
    string Name);