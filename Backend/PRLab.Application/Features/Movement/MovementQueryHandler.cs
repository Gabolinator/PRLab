using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Movement;

public sealed class MovementQueryHandler(IMovementRepository repository) :
    IRequestHandler<GetMovementQuery, MovementEntity?>,
    IRequestHandler<ListMovementsQuery, IReadOnlyCollection<MovementEntity>>
{
    public Task<MovementEntity?> Handle(GetMovementQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.Id, cancellationToken);

    public Task<IReadOnlyCollection<MovementEntity>> Handle(ListMovementsQuery request, CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);
}
