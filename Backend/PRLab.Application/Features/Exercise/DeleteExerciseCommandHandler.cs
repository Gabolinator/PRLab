using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Exercise;

public sealed class DeleteExerciseCommandHandler(IExerciseRepository repository, ICurrentUserService userService)
    : IRequestHandler<DeleteExerciseCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteExerciseCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
        {
            return Result<bool>.Failure(ApplicationError.Validation("id", "Exercise id cannot be empty."));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(cancellationToken) : null;
        if (user is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var exercise = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (exercise is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (user.Role != UserRole.Admin && !exercise.Ownership.IsOwnedBy(user))
        {
            return Result<bool>.Failure(new ApplicationError(exercise.Visibility.IsVisibleToUser(user.Id)
                ? ApplicationErrorKind.Forbidden : ApplicationErrorKind.NotFound));
        }

        if (await repository.HasDependenciesAsync(request.Id, cancellationToken))
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Exercise is referenced by workouts or other exercises and cannot be deleted."));
        }

        exercise.MarkDeleted(user);
        await repository.UpdateAsync(exercise, cancellationToken);
        return Result<bool>.SuccessResult(true);
    }
}
