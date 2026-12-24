using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Workout;

public sealed class DeleteWorkoutCommandHandler(IWorkoutRepository repository, ICurrentUserService userService)
    : IRequestHandler<DeleteWorkoutCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteWorkoutCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
        {
            return Result<bool>.Failure(ApplicationError.Validation("id", "Workout id cannot be empty."));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(cancellationToken) : null;
        if (user is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var workout = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (workout is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (user.Role != UserRole.Admin && !workout.Ownership.IsOwnedBy(user))
        {
            return Result<bool>.Failure(new ApplicationError(workout.Visibility.IsVisibleToUser(user.Id)
                ? ApplicationErrorKind.Forbidden : ApplicationErrorKind.NotFound));
        }

        // Workout blocks have their own lifecycle and may be shared. Soft-deleting a workout preserves those references.
        workout.MarkDeleted(user);
        await repository.UpdateAsync(workout, cancellationToken);
        return Result<bool>.SuccessResult(true);
    }
}
