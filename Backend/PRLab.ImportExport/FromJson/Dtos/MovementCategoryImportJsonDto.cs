using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson.Dtos;

public sealed record MovementCategoryImportJsonDto : EntityImportData
{

    
    public BaseMovementCategory BaseMovementCategory { get; set; }

    public DescriptionImportJsonDto? Description { get; init; }

    public static MovementCategoryImportJsonDto FromMovementCategory(MovementCategory category)
    {
        ArgumentNullException.ThrowIfNull(category);

        return new MovementCategoryImportJsonDto
        {
            Id = category.Id.Value,
            Name = category.Name,
            NameKey = category.NameKey,
            BaseMovementCategory =  category.BaseMovementCategory,
            Description = category.Description is null
                ? null
                : DescriptionImportJsonDto.FromDescription(category.Description),
            Action = ImportOperation.Ignore,
            Origin = category.Ownership.Origin,
            OwnerUserId = category.Ownership.OwnerUserId?.Value,
            VisibilityScope = category.Visibility.Scope
        };
    }
    
}
