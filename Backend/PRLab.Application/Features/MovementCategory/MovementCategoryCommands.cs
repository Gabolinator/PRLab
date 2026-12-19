using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using Category = PRLab.Domain.Model.Entity.MovementCategory;

namespace PRLab.Application.Features.MovementCategory;

public sealed record CreateMovementCategoryCommand(
    string Name,
    BaseMovementCategory BaseCategory,
    VisibilityScope Visibility,
    string? DescriptionContent = null,
    LocalizationHelper.Language? DescriptionLanguage = null) : IRequest<Result<Category>>;

public sealed record UpdateMovementCategoryCommand(MovementCategoryId Id, MovementCategoryUpdate Update) : IRequest<Result<Category>>;
public sealed record DeleteMovementCategoryCommand(MovementCategoryId Id) : IRequest<Result<bool>>;
