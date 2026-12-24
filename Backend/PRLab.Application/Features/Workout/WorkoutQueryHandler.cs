using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using WorkoutEntity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.Application.Features.Workout;

public sealed class WorkoutQueryHandler(IWorkoutRepository repository, ICurrentUserService userService) :
    IRequestHandler<GetWorkoutQuery, WorkoutEntity?>,
    IRequestHandler<ListWorkoutsQuery, IReadOnlyCollection<WorkoutEntity>>,
    IRequestHandler<ListMyWorkoutsQuery, Result<IReadOnlyList<WorkoutEntity>>>
{
    public Task<WorkoutEntity?> Handle(GetWorkoutQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.Id, cancellationToken);

    public Task<IReadOnlyCollection<WorkoutEntity>> Handle(ListWorkoutsQuery request, CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);

    public async Task<Result<IReadOnlyList<WorkoutEntity>>> Handle(ListMyWorkoutsQuery request, CancellationToken cancellationToken)
    {
        var user = await userService.GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Result<IReadOnlyList<WorkoutEntity>>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        return Result<IReadOnlyList<WorkoutEntity>>.SuccessResult(await repository.ListByAuthorIdAsync(user.Id, cancellationToken));
    }
}
