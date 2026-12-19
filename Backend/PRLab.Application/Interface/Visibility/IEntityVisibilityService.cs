using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Interface.Visibility;

public interface IEntityVisibilityService
{
    Task<Result<bool>> ChangeVisibilityAsync(EntityType entityType, Guid entityId, VisibilityScope visibilityScope, CancellationToken ct = default);
}
