using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;

namespace PRLab.Management.Web.Models.Forms.Workout;

public sealed class WorkoutFormModel : IValidatableObject
{
    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public VisibilityScope Visibility { get; set; } = VisibilityScope.Private;
    public EstimatedDuration? EstimatedDuration { get; set; }
    public List<WorkoutBlockAssignmentPutDTO> Blocks { get; set; } = [];

    public WorkoutFormModel Copy() => JsonSerializer.Deserialize<WorkoutFormModel>(JsonSerializer.Serialize(this))!;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Name) && StringNormalization.NormalizeNameKey(Name).Length is 0 or > 200)
        {
            yield return new ValidationResult("Enter a name with a valid normalized value.", [nameof(Name)]);
        }

        var descriptionLength = Description?.Trim().Length ?? 0;
        if (descriptionLength is > 0 and (< 3 or > 1024))
        {
            yield return new ValidationResult("Description must contain between 3 and 1024 characters.", [nameof(Description)]);
        }

        if (!WorkoutFormValidation.IsValidDuration(EstimatedDuration))
        {
            yield return new ValidationResult("Enter a valid expected duration or duration range.", [nameof(EstimatedDuration)]);
        }

        foreach (var error in WorkoutFormValidation.ValidateBlocks(Blocks))
        {
            yield return new ValidationResult(error, [nameof(Blocks)]);
        }
    }
}
