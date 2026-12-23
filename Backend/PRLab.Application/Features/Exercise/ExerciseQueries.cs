using MediatR;
using PRLab.Domain.Model.Value.Identifier;
using ExerciseEntity = PRLab.Domain.Model.Entity.Exercise;

namespace PRLab.Application.Features.Exercise;

public sealed record GetExerciseQuery(ExerciseId Id) : IRequest<ExerciseEntity?>;

public sealed record ListExercisesQuery : IRequest<IReadOnlyCollection<ExerciseEntity>>;

public sealed record ListExercisesByMovementQuery(MovementId MovementId) : IRequest<IReadOnlyCollection<ExerciseEntity>>;
