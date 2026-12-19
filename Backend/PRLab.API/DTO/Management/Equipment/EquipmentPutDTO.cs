using System.ComponentModel.DataAnnotations;
using PRLab.API.DTO.Management.Description;

namespace PRLab.API.DTO.Management.Equipment;

/// <summary>
/// DTO used for PUT operations on equipment resources.
/// </summary>
public record EquipmentPutDTO : IValidatableObject
{
    [StringLength(256, MinimumLength = 2)]
    public string? Name { get; set; }

    public DescriptionPutDTO? Description { get; set; }

    [System.ComponentModel.Description("Omitted or null preserves aliases; an empty array clears all aliases; a non-empty array replaces them.")]
    public IReadOnlyList<string>? Aliases { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Name is not null && string.IsNullOrWhiteSpace(Name))
        {
            yield return new ValidationResult("Name is required when provided.", [nameof(Name)]);
        }
    }
}
