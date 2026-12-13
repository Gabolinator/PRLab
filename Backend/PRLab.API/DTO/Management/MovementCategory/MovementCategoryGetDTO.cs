using PRLab.API.DTO.Management.Description;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Management.MovementCategory;


public record MovementCategoryGetDTO(
    MovementCategoryId Id,
    string Name,
    DescriptionGetDTO? Description,
    BaseMovementCategory BaseCategory,
    VisibilityScope Visibility)
{
}