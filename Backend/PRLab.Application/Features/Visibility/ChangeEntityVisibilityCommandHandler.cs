using MediatR;
using PRLab.Application.Interface.Visibility;
using PRLab.Application.Results;

namespace PRLab.Application.Features.Visibility;

public sealed class ChangeEntityVisibilityCommandHandler(IEntityVisibilityService visibilityService)
    : IRequestHandler<ChangeEntityVisibilityCommand, Result<bool>>
{
    public Task<Result<bool>> Handle(ChangeEntityVisibilityCommand request, CancellationToken cancellationToken) =>
        visibilityService.ChangeVisibilityAsync(request.EntityType, request.EntityId, request.VisibilityScope, cancellationToken);
}
