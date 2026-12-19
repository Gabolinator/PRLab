using System.ComponentModel.DataAnnotations;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Models.Forms.Muscle;

public sealed record MuscleFormModel : IValidatableObject
{
    public Guid? Id { get; init; }

    [Required, StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(256)]
    public string? LatinName { get; set; }

    [Required, EnumDataType(typeof(BodySection))]
    public BodySection? BodySection { get; set; }

    public string? Description { get; set; }

    public bool RequiresDescription { get; init; }

    public List<MuscleFunctionFormModel> Functions { get; set; } = [];

    public List<MuscleAntagonistFormModel> Antagonists { get; set; } = [];

    public MuscleFormModel Copy() => this with { Functions = [..Functions], Antagonists = [..Antagonists] };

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

        if (Functions.Any(assignment => !Enum.IsDefined(assignment.Function) || !Enum.IsDefined(assignment.Role)) ||
            Functions.Select(assignment => assignment.Function).Distinct().Count() != Functions.Count)
        {
            yield return new ValidationResult("Each muscle function must have one valid role and occur only once.", [nameof(Functions)]);
        }

        if (Antagonists.Any(antagonist => antagonist.Id == Guid.Empty || antagonist.Id == Id) ||
            Antagonists.Select(antagonist => antagonist.Id).Distinct().Count() != Antagonists.Count)
        {
            yield return new ValidationResult("Choose distinct muscles other than the muscle being edited.", [nameof(Antagonists)]);
        }
    }
}
