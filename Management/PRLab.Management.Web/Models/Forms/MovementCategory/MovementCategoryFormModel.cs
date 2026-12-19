using System.ComponentModel.DataAnnotations;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Models.Forms.MovementCategory;

public sealed record MovementCategoryFormModel : IValidatableObject
{
    [Required, StringLength(256, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required, EnumDataType(typeof(BaseMovementCategory))]
    public BaseMovementCategory? BaseCategory { get; set; }

    [Required, EnumDataType(typeof(VisibilityScope))]
    public VisibilityScope? Visibility { get; set; } = VisibilityScope.Private;

    public bool RequiresDescription { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Name) && Name.Trim().Length < 2)
        {
            yield return new ValidationResult("Name must contain at least 2 characters.", [nameof(Name)]);
        }

        var length = Description?.Trim().Length ?? 0;
        if ((RequiresDescription || length > 0) && (length is < 3 or > 1024))
        {
            yield return new ValidationResult("Description must contain between 3 and 1024 characters.", [nameof(Description)]);
        }
    }
}
