using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Movement;

public sealed record DeleteMovementCommand(MovementId Id) : IRequest<Result<bool>>;
