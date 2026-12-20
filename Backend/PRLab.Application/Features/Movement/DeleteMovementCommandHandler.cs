using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Movement;

public sealed class DeleteMovementCommandHandler(IMovementRepository repository, ICurrentUserService userService)
    : IRequestHandler<DeleteMovementCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteMovementCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
            return Result<bool>.Failure(ApplicationError.Validation("id", "Movement id cannot be empty."));

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(cancellationToken) : null;
        if (user is null)
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));

        var movement = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (movement is null)
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));

        if (user.Role != UserRole.Admin && !movement.Ownership.IsOwnedBy(user))
            return Result<bool>.Failure(new ApplicationError(movement.Visibility.IsVisibleToUser(user.Id)
                ? ApplicationErrorKind.Forbidden : ApplicationErrorKind.NotFound));

        if (await repository.HasDependenciesAsync(request.Id, cancellationToken))
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Movement is referenced by exercises or variants and cannot be deleted."));

        ((IAudited)movement).MarkDeleted(user);
        await repository.UpdateAsync(movement, cancellationToken);
        return Result<bool>.SuccessResult(true);
    }
}
