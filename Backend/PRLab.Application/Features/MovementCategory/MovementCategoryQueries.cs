using MediatR;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;
using Category = PRLab.Domain.Model.Entity.MovementCategory;

namespace PRLab.Application.Features.MovementCategory;

public sealed record GetMovementCategoryQuery(MovementCategoryId Id) : IRequest<Category?>;
public sealed record GetMovementCategoryByNameQuery(string Name) : IRequest<Category?>;
public sealed record ListMovementCategoriesQuery(BaseMovementCategory? BaseCategory = null) : IRequest<IReadOnlyCollection<Category>>;
