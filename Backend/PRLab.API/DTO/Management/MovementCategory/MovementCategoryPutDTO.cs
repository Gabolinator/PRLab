using System.ComponentModel.DataAnnotations;
using PRLab.API.DTO.Management.Description;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.API.DTO.Management.MovementCategory;


public record MovementCategoryPutDTO
{

    [StringLength(256, MinimumLength = 2)]
    public string? Name { get; set; }

    public BaseMovementCategory? BaseMovementCategory { get; init; }
    
    public DescriptionPutDTO? Description { get; set; } = default!;
}
