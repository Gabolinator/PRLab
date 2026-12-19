using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.Visibility;

public sealed record ChangeEntityVisibilityCommand(
    EntityType EntityType,
    Guid EntityId,
    VisibilityScope VisibilityScope) : IRequest<Result<bool>>;
