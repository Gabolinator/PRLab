using System.ComponentModel.DataAnnotations;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;

namespace PRLab.Management.Web.Models.Forms.Movement;

public sealed record MovementFormModel : IValidatableObject
{
    public Guid? Id { get; init; }

    [Required, StringLength(256, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool RequiresDescription { get; init; }

    [Required]
    public MovementReference? Category { get; set; }
    public MovementReference? VariantOfMovement { get; set; }
    [EnumDataType(typeof(WorkTargetType))]
    public WorkTargetType DefaultWorkTargetType { get; set; } = WorkTargetType.Repetitions;
    public List<WorkTargetType> AllowedWorkTargetTypes { get; set; } = [WorkTargetType.Repetitions];
    public List<LoadTargetType> AllowedLoadTargetTypes { get; set; } = [];
    [EnumDataType(typeof(MovementLaterality))]
    public MovementLaterality Laterality { get; set; }
    [EnumDataType(typeof(MovementTechnique))]
    public MovementTechnique? Technique { get; set; }
    [EnumDataType(typeof(MovementPattern))]
    public MovementPattern? PrimaryPattern { get; set; }
    public List<MovementPattern> Patterns { get; set; } = [];
    [EnumDataType(typeof(VisibilityScope))]
    public VisibilityScope Visibility { get; set; } = VisibilityScope.Private;
    public List<string> Aliases { get; set; } = [];
    public List<MovementMuscleFormModel> Muscles { get; set; } = [];
    public List<MovementEquipmentFormModel> EquipmentRequirements { get; set; } = [];
    public List<MovementPositionFormModel> ExecutionPositions { get; set; } = [];
    public Dictionary<RepPositionExecutionIntent, Guid> DefaultPositions { get; set; } = [];

    public MovementFormModel Copy() => this with
    {
        AllowedWorkTargetTypes = [..AllowedWorkTargetTypes],
        AllowedLoadTargetTypes = [..AllowedLoadTargetTypes],
        Patterns = [..Patterns],
        Aliases = [..Aliases],
        Muscles = [..Muscles],
        EquipmentRequirements = EquipmentRequirements.Select(requirement => requirement.Copy()).ToList(),
        ExecutionPositions = ExecutionPositions.Select(position => position with { }).ToList(),
        DefaultPositions = new(DefaultPositions)
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Name) && StringNormalization.NormalizeName(Name).Length < 2)
            yield return new ValidationResult("Name must contain at least 2 characters.", [nameof(Name)]);

        var descriptionLength = StringNormalization.NormalizeOptionalText(Description)?.Length ?? 0;
        if ((RequiresDescription || descriptionLength > 0) && descriptionLength is < 3 or > 1024)
            yield return new ValidationResult("Description must contain between 3 and 1024 characters.", [nameof(Description)]);

        if (Category?.Id == Guid.Empty)
            yield return new ValidationResult("Choose a movement category.", [nameof(Category)]);

        if (VariantOfMovement is { } variant && (variant.Id == Guid.Empty || variant.Id == Id))
            yield return new ValidationResult("Choose a movement other than this one.", [nameof(VariantOfMovement)]);

        if (AllowedWorkTargetTypes.Any(target => !Enum.IsDefined(target)))
            yield return new ValidationResult("Choose valid work targets.", [nameof(AllowedWorkTargetTypes)]);

        if (AllowedLoadTargetTypes.Any(target => !Enum.IsDefined(target)))
            yield return new ValidationResult("Choose valid load targets.", [nameof(AllowedLoadTargetTypes)]);

        if (Aliases.Any(alias => string.IsNullOrWhiteSpace(alias) || alias.Trim().Length > 256 ||
                string.IsNullOrEmpty(StringNormalization.NormalizeNameKey(alias))) ||
            Aliases.Select(StringNormalization.NormalizeNameKey).Distinct(StringComparer.Ordinal).Count() != Aliases.Count)
            yield return new ValidationResult("Aliases must have distinct non-empty normalized values of at most 256 characters.", [nameof(Aliases)]);

        if (Patterns.Any(pattern => pattern == MovementPattern.Complex || !Enum.IsDefined(pattern)))
            yield return new ValidationResult("Complex is a primary pattern summary, not a pattern tag.", [nameof(Patterns)]);

        if (Muscles.Any(muscle => muscle.MuscleId == Guid.Empty || !Enum.IsDefined(muscle.Role)) ||
            Muscles.Select(muscle => muscle.MuscleId).Distinct().Count() != Muscles.Count)
            yield return new ValidationResult("Each muscle must have one valid role and occur only once.", [nameof(Muscles)]);

        if (EquipmentRequirements.Any(requirement => string.IsNullOrWhiteSpace(requirement.GroupKey) ||
                !Enum.IsDefined(requirement.Kind) || requirement.Equipment.Count == 0 ||
                requirement.Equipment.Any(equipment => equipment.Id == Guid.Empty)) ||
            EquipmentRequirements.GroupBy(requirement => (requirement.GroupKey.Trim().ToLowerInvariant(), requirement.Kind))
                .Any(group => group.Count() > 1))
            yield return new ValidationResult("Equipment requirements must have a unique group and kind, and at least one equipment option.", [nameof(EquipmentRequirements)]);

        if (Id is null)
        {
            if (ExecutionPositions.Any(position => !position.IsValid()) ||
                ExecutionPositions.Select(position => StringNormalization.NormalizeNameKey(position.Name)).Distinct().Count() != ExecutionPositions.Count)
                yield return new ValidationResult("Execution positions require distinct names and valid position types.", [nameof(ExecutionPositions)]);

            if (DefaultPositions.Any(entry => !ExecutionPositions.Any(position => position.Key == entry.Value && position.Supports(entry.Key))))
                yield return new ValidationResult("Each default must reference a position supporting that intent.", [nameof(DefaultPositions)]);
        }
    }
}
