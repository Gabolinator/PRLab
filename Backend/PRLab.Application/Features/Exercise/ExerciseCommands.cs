using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;

namespace PRLab.Application.Features.Exercise;

public sealed record CreateExerciseCommand : IRequest<Result<ExerciseEntity>>
{
    public required string Name { get; init; }
    public string? DescriptionContent { get; init; }
    public LocalizationHelper.Language? DescriptionLanguage { get; init; }
    public IReadOnlyList<string>? Aliases { get; init; }
    public IReadOnlyCollection<ExerciseStepUpdate> Steps { get; init; } = [];
    public required VisibilityScope Visibility { get; init; }
}

public sealed record UpdateExerciseCommand(ExerciseId Id, ExerciseUpdate Update) : IRequest<Result<ExerciseEntity>>;

public sealed record DeleteExerciseCommand(ExerciseId Id) : IRequest<Result<bool>>;
