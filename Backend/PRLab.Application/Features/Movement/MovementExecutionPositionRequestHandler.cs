using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Movement;

public sealed class MovementExecutionPositionRequestHandler(IMovementRepository repository, ICurrentUserService userService) :
    IRequestHandler<ListMovementExecutionPositionsQuery, Result<IReadOnlyList<MovementExecutionPosition>>>,
    IRequestHandler<GetMovementExecutionPositionQuery, Result<MovementExecutionPosition>>,
    IRequestHandler<ListMovementDefaultExecutionPositionsQuery, Result<IReadOnlyList<MovementDefaultExecutionPosition>>>,
    IRequestHandler<CreateMovementExecutionPositionCommand, Result<MovementExecutionPosition>>,
    IRequestHandler<UpdateMovementExecutionPositionCommand, Result<MovementExecutionPosition>>,
    IRequestHandler<DeleteMovementExecutionPositionCommand, Result<bool>>,
    IRequestHandler<SetMovementDefaultExecutionPositionCommand, Result<bool>>,
    IRequestHandler<ClearMovementDefaultExecutionPositionCommand, Result<bool>>
{
    public Task<Result<IReadOnlyList<MovementExecutionPosition>>> Handle(ListMovementExecutionPositionsQuery request, CancellationToken ct) =>
        ReadAsync(request.MovementId, movement => Result<IReadOnlyList<MovementExecutionPosition>>.SuccessResult(
            movement.ExecutionPositions.OrderBy(position => position.NameKey, StringComparer.Ordinal).ToArray()), ct);

    public Task<Result<MovementExecutionPosition>> Handle(GetMovementExecutionPositionQuery request, CancellationToken ct) =>
        request.PositionId.Value == Guid.Empty
            ? Task.FromResult(InvalidId<MovementExecutionPosition>("Position id cannot be empty."))
            : ReadAsync(request.MovementId, movement => movement.GetExecutionPosition(request.PositionId) is { } position
                ? Result<MovementExecutionPosition>.SuccessResult(position) : NotFound<MovementExecutionPosition>(), ct);

    public Task<Result<IReadOnlyList<MovementDefaultExecutionPosition>>> Handle(ListMovementDefaultExecutionPositionsQuery request, CancellationToken ct) =>
        ReadAsync(request.MovementId, movement => Result<IReadOnlyList<MovementDefaultExecutionPosition>>.SuccessResult(
            movement.DefaultExecutionPositions.OrderBy(entry => entry.Intent).ToArray()), ct);

    public Task<Result<MovementExecutionPosition>> Handle(CreateMovementExecutionPositionCommand request, CancellationToken ct) =>
        WriteAsync(request.MovementId, (movement, user) => Result<MovementExecutionPosition>.SuccessResult(
            movement.AddExecutionPosition(request.Position.Name, request.Position.PositionType,
                request.Position.SupportsPause, request.Position.SupportsIsometricHold, user)), ct);

    public Task<Result<MovementExecutionPosition>> Handle(UpdateMovementExecutionPositionCommand request, CancellationToken ct) =>
        WritePositionAsync(request.MovementId, request.PositionId, (movement, position, user) =>
        {
            movement.UpdateExecutionPosition(position.Id, request.Position.Name, request.Position.PositionType,
                request.Position.SupportsPause, request.Position.SupportsIsometricHold, user);
            return Result<MovementExecutionPosition>.SuccessResult(position);
        }, ct);

    public Task<Result<bool>> Handle(DeleteMovementExecutionPositionCommand request, CancellationToken ct) =>
        WritePositionAsync(request.MovementId, request.PositionId, (movement, position, user) =>
        {
            movement.RemoveExecutionPosition(position.Id, user);
            return Result<bool>.SuccessResult(true);
        }, ct);

    public Task<Result<bool>> Handle(SetMovementDefaultExecutionPositionCommand request, CancellationToken ct) =>
        WriteAsync(request.MovementId, (movement, user) =>
        {
            movement.SetDefaultExecutionPosition(request.Intent, request.PositionId, user);
            return Result<bool>.SuccessResult(true);
        }, ct);

    public Task<Result<bool>> Handle(ClearMovementDefaultExecutionPositionCommand request, CancellationToken ct) =>
        WriteAsync(request.MovementId, (movement, user) =>
        {
            movement.ClearDefaultExecutionPosition(request.Intent, user);
            return Result<bool>.SuccessResult(true);
        }, ct);

    private async Task<Result<T>> ReadAsync<T>(MovementId id, Func<MovementEntity, Result<T>> read, CancellationToken ct)
    {
        if (id.Value == Guid.Empty)
            return InvalidId<T>("Movement id cannot be empty.");

        var movement = await repository.GetByIdAsync(id, ct);
        return movement is null ? NotFound<T>() : read(movement);
    }

    private Task<Result<T>> WritePositionAsync<T>(MovementId movementId, MovementExecutionPositionId positionId,
        Func<MovementEntity, MovementExecutionPosition, User, Result<T>> write, CancellationToken ct) =>
        positionId.Value == Guid.Empty
            ? Task.FromResult(InvalidId<T>("Position id cannot be empty."))
            : WriteAsync(movementId, (movement, user) => movement.GetExecutionPosition(positionId) is { } position
                ? write(movement, position, user) : NotFound<T>(), ct);

    private async Task<Result<T>> WriteAsync<T>(MovementId id, Func<MovementEntity, User, Result<T>> write, CancellationToken ct)
    {
        if (id.Value == Guid.Empty)
            return InvalidId<T>("Movement id cannot be empty.");

        var user = await userService.GetCurrentUserAsync(ct);
        if (user is null)
            return Result<T>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));

        var movement = await repository.GetTrackedByIdAsync(id, ct);
        if (movement is null)
            return NotFound<T>();
        if (user.Role != UserRole.Admin && !movement.Ownership.IsOwnedBy(user))
            return Result<T>.Failure(new ApplicationError(ApplicationErrorKind.Forbidden));

        try
        {
            var result = write(movement, user);
            if (result.Success)
                await repository.UpdateAsync(movement, ct);
            return result;
        }
        catch (ArgumentException)
        {
            return Result<T>.Failure(new ApplicationError(ApplicationErrorKind.Validation, "The request contains invalid values."));
        }
        catch (InvalidOperationException)
        {
            return Result<T>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "The operation conflicts with the current resource state."));
        }
    }

    private static Result<T> InvalidId<T>(string message) =>
        Result<T>.Failure(new ApplicationError(ApplicationErrorKind.Validation, message));

    private static Result<T> NotFound<T>() => Result<T>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
}
