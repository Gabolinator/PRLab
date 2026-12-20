using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Movement;

public sealed record ListMovementExecutionPositionsQuery(MovementId MovementId) : IRequest<Result<IReadOnlyList<MovementExecutionPosition>>>;
public sealed record GetMovementExecutionPositionQuery(MovementId MovementId, MovementExecutionPositionId PositionId) : IRequest<Result<MovementExecutionPosition>>;
public sealed record ListMovementDefaultExecutionPositionsQuery(MovementId MovementId) : IRequest<Result<IReadOnlyList<MovementDefaultExecutionPosition>>>;
public sealed record CreateMovementExecutionPositionCommand(MovementId MovementId, MovementPositionInput Position) : IRequest<Result<MovementExecutionPosition>>;
public sealed record UpdateMovementExecutionPositionCommand(MovementId MovementId, MovementExecutionPositionId PositionId, MovementPositionInput Position) : IRequest<Result<MovementExecutionPosition>>;
public sealed record DeleteMovementExecutionPositionCommand(MovementId MovementId, MovementExecutionPositionId PositionId) : IRequest<Result<bool>>;
public sealed record SetMovementDefaultExecutionPositionCommand(MovementId MovementId, RepPositionExecutionIntent Intent, MovementExecutionPositionId PositionId) : IRequest<Result<bool>>;
public sealed record ClearMovementDefaultExecutionPositionCommand(MovementId MovementId, RepPositionExecutionIntent Intent) : IRequest<Result<bool>>;
