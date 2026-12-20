using MediatR;
using PRLab.Domain.Model.Value.Identifier;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Movement;

public sealed record GetMovementQuery(MovementId Id) : IRequest<MovementEntity?>;
public sealed record ListMovementsQuery : IRequest<IReadOnlyCollection<MovementEntity>>;
