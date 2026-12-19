using System.ComponentModel.DataAnnotations;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;

namespace PRLab.Management.Web.Models.Forms.Equipment;

public sealed class EquipmentFormModel : IValidatableObject
{
    public const int MaxAliasLength = 256;

    public EntityFormMode Mode { get; private init; }
    public bool RequiresDescription { get; private init; }

    [Required]
    [StringLength(256, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public VisibilityScope? Visibility { get; set; } = VisibilityScope.Private;

    public List<string> Aliases { get; private init; } = [];

    public static EquipmentFormModel Create() => new() { Mode = EntityFormMode.Create };

    internal static EquipmentFormModel CreateForEdit(IEnumerable<string> aliases, bool requiresDescription) => new()
    {
        Mode = EntityFormMode.Edit,
        Aliases = [..aliases],
        RequiresDescription = requiresDescription
    };

    public EquipmentFormModel Copy() => new()
    {
        Mode = Mode,
        RequiresDescription = RequiresDescription,
        Name = Name,
        Description = Description,
        Visibility = Visibility,
        Aliases = [..Aliases]
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Name) && Name.Trim().Length < 2)
        {
            yield return new ValidationResult("Name must contain at least 2 characters.", [nameof(Name)]);
        }

        var descriptionLength = Description?.Trim().Length ?? 0;
        if (RequiresDescription || descriptionLength > 0)
        {
            if (descriptionLength is < 3 or > 1024)
            {
                yield return new ValidationResult("Description must contain between 3 and 1024 characters.", [nameof(Description)]);
            }
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var alias in Aliases)
        {
            var error = ValidateAlias(alias, keys);
            if (error is not null)
            {
                yield return new ValidationResult(error, [nameof(Aliases)]);
            }
        }
    }

    public string? AddAlias(string? alias)
    {
        var keys = Aliases.Select(StringNormalization.NormalizeNameKey).ToHashSet(StringComparer.Ordinal);
        var error = ValidateAlias(alias, keys);
        if (error is null)
        {
            Aliases.Add(alias!.Trim());
        }

        return error;
    }

    private static string? ValidateAlias(string? alias, HashSet<string> keys)
    {
        if (string.IsNullOrWhiteSpace(alias) || alias.Trim().Length > MaxAliasLength)
        {
            return $"An alias must contain between 1 and {MaxAliasLength} characters.";
        }

        var key = StringNormalization.NormalizeNameKey(alias);
        if (string.IsNullOrEmpty(key))
        {
            return "An alias must have a non-empty normalized value.";
        }

        return keys.Add(key) ? null : $"Alias '{alias.Trim()}' already exists.";
    }
}
