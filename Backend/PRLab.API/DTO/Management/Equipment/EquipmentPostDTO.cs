using System.ComponentModel.DataAnnotations;
using PRLab.API.DTO.Management.Description;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.DTO.Management.Equipment;

/// <summary>
/// Payload used to create a new equipment entity along with its descriptor.
/// </summary>
public record EquipmentPostDTO
{
    [Required]
    [StringLength(256, MinimumLength = 2)]
    public string Name { get; init; } = string.Empty;
    
    public DescriptionPostDTO? Descriptor { get; set; } = null;
    
    public VisibilityScope? VisibilityScope { get; init; }

    [System.ComponentModel.Description("Optional equipment aliases. Omission, null, or an empty array creates equipment without aliases.")]
    public IReadOnlyList<string>? Aliases { get; init; }
}
