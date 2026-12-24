using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;
using WorkoutEntity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.Application.Features.Workout;

public sealed record GetWorkoutQuery(WorkoutId Id) : IRequest<WorkoutEntity?>;

public sealed record ListWorkoutsQuery : IRequest<IReadOnlyCollection<WorkoutEntity>>;

public sealed record ListMyWorkoutsQuery : IRequest<Result<IReadOnlyList<WorkoutEntity>>>;
