using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson.Dtos;

public class MovementCategorySeedJsonDto
{
   public Guid? Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string NameKey { get; init; } = string.Empty;
    
    public BaseMovementCategory BaseMovementCategory { get; set; }

    public DescriptionSeedJsonDto? Description { get; init; }
    
    public DataOrigin Origin { get; init; } = DataOrigin.BuiltIn;

    public Guid? OwnerUserId { get; init; }
    
    public VisibilityScope? VisibilityScope { get; init; }

    public SeedAction Action { get; init; } = SeedAction.Ignore;

    public static MovementCategorySeedJsonDto FromMovementCategory(MovementCategory category)
    {
        ArgumentNullException.ThrowIfNull(category);

        // Existing seed export defaults Origin to BuiltIn and leaves OwnerUserId null.
        // See the Movement Category seed JSON import limitations in Documentation/Development.md.
        return new MovementCategorySeedJsonDto
        {
            Id = category.Id.Value,
            Name = category.Name,
            NameKey = category.NameKey,
            BaseMovementCategory =  category.BaseMovementCategory,
            Description = category.Description is null
                ? null
                : DescriptionSeedJsonDto.FromDescription(category.Description),
            Action = SeedAction.Ignore,
            VisibilityScope = category.Visibility.Scope
        };
    }
    
}
