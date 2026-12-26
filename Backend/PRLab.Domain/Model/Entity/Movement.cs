using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Ownership;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Policies;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement : IAudited, IDescribed, IOwnedData, IVisibilityScoped
{
    public MovementId Id { get; init; }

    public string Name { get; private set; } = string.Empty;
    
    public string NameKey { get; private set; } = string.Empty;

    private readonly List<MovementAlias> aliases = [];

    public IReadOnlyCollection<MovementAlias> Aliases => aliases.AsReadOnly();

    public void AddAlias(string value) => AddAlias(Alias.New(value));

    public void AddAlias(Alias alias)
    {
        ArgumentNullException.ThrowIfNull(alias);
        if (aliases.Any(relation => relation.AliasValueKey == alias.ValueKey))
        {
            throw new InvalidOperationException($"Alias '{alias.Value}' already exists for '{Name}'.");
        }

        aliases.Add(MovementAlias.New(Id, alias));
    }

    public bool RemoveAlias(string value)
    {
        var valueKey = Alias.GetValueKey(value);
        var relation = aliases.SingleOrDefault(link => link.AliasValueKey == valueKey);

        return relation is not null && aliases.Remove(relation);
    }

    public bool UpdateAliases(IReadOnlyCollection<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var requested = values.Select(Alias.New).ToDictionary(alias => alias.ValueKey, StringComparer.Ordinal);
        var changed = aliases.RemoveAll(relation => !requested.ContainsKey(relation.AliasValueKey)) > 0;
        var existingKeys = aliases.Select(relation => relation.AliasValueKey).ToHashSet(StringComparer.Ordinal);
        foreach (var alias in requested.Values)
        {
            if (existingKeys.Add(alias.ValueKey))
            {
                AddAlias(alias);
                changed = true;
            }
        }

        return changed;
    }

    public MovementCategoryId MovementCategoryId { get; private set; }

    public MovementCategory MovementCategory { get; private set; } = null!;

    public MovementLaterality Laterality { get; private set; }
    
    public MovementTechnique? Technique { get; private set; }

    public MovementId? VariantOfId { get; private set; }

    public Movement? VariantOf { get; private set; }

    private readonly List<Movement> variants = [];

    public IReadOnlyCollection<Movement> Variants => variants;
    
    public MovementPattern? PrimaryPattern { get; private set; }

    private readonly List<MovementPatternTag> patterns = [];

    public IReadOnlyCollection<MovementPatternTag> Patterns => patterns;

    private readonly List<MovementMuscle> muscles = [];

    public IReadOnlyCollection<MovementMuscle> Muscles => muscles;

    private readonly List<MovementEquipmentRequirement> equipmentRequirements = [];
    
    public IReadOnlyCollection<MovementEquipmentRequirement> EquipmentRequirements => equipmentRequirements;

    public WorkTargetType DefaultWorkTargetType { get; private set; }

    private readonly List<MovementAllowedWorkTarget> allowedWorkTargets = [];

    public IReadOnlyCollection<MovementAllowedWorkTarget> AllowedWorkTargets => allowedWorkTargets;

    public HashSet<WorkTargetType> AllowedWorkTargetTypes => AllowedWorkTargets
        .Select(allowedWorkTarget => allowedWorkTarget.TargetType)
        .ToHashSet();

    private List<LoadTargetType> allowedLoadTargetTypes = [];

    public IReadOnlyCollection<LoadTargetType> AllowedLoadTargetTypes => allowedLoadTargetTypes.AsReadOnly();
    
    public Description Description { get; private set; } = null!;
    
    public OwnershipInfo Ownership { get; private set; } = null!;

    public AuditInfo Audit { get; private set; } = null!;
    
    public VisibilityInfo Visibility { get; private set; } = null!;

    private Movement()
    {
        // EF Core
    }
    
    private Movement(
        MovementId id,
        string name,
        MovementCategory movementCategory,
        Description description,
        AuditInfo audit,
        OwnershipInfo ownership,
        VisibilityInfo visibility,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality = MovementLaterality.Bilateral,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        MovementTechnique? technique = null)
    {
        ValidateTechnique(technique);
        DomainGuard.NotEmptyId(
            id.Value,
            nameof(id));

        DomainGuard.NotEmptyName(
            name,
            nameof(name));

        ArgumentNullException.ThrowIfNull(movementCategory);
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(ownership);
        ArgumentNullException.ThrowIfNull(visibility);

        DataAccessPolicy.ValidateOwnership(
            ownership.Origin,
            ownership.OwnerUserId);

        DataAccessPolicy.ValidateVisibility(
            ownership.Origin,
            visibility.Scope);

        Id = id;
        SetName(name);
        MovementCategory = movementCategory;
        MovementCategoryId = movementCategory.Id;
        Laterality = laterality;
        Technique = technique;
        Description = description;
        Audit = audit;
        Ownership = ownership;
        Visibility = visibility;

        SetWorkTargetTypesDuringCreation(
            defaultWorkTargetType,
            allowedWorkTargetTypes);
    }

    private Movement(
        MovementId id,
        string name,
        MovementCategoryId movementCategoryId,
        Description description,
        AuditInfo audit,
        OwnershipInfo ownership,
        VisibilityInfo visibility,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality = MovementLaterality.Bilateral,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        MovementTechnique? technique = null)
    {
        ValidateTechnique(technique);
        DomainGuard.NotEmptyId(
            id.Value,
            nameof(id));

        DomainGuard.NotEmptyName(
            name,
            nameof(name));

        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(audit);
        ArgumentNullException.ThrowIfNull(ownership);
        ArgumentNullException.ThrowIfNull(visibility);

        DataAccessPolicy.ValidateOwnership(
            ownership.Origin,
            ownership.OwnerUserId);

        DataAccessPolicy.ValidateVisibility(
            ownership.Origin,
            visibility.Scope);

        Id = id;
        SetName(name);
        MovementCategoryId = movementCategoryId;
        Laterality = laterality;
        Technique = technique;
        Description = description;
        Audit = audit;
        Ownership = ownership;
        Visibility = visibility;

        SetWorkTargetTypesDuringCreation(
            defaultWorkTargetType,
            allowedWorkTargetTypes);
    }

    public static Movement NewBuiltIn(
        string name,
        MovementCategoryId movementCategoryId,
        string? description,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        User? createdBy = null,
        VisibilityScope? visibilityScope = null,
        MovementTechnique? technique = null)
    {
        var ownership = OwnershipInfo.BuiltIn();

        return new Movement(
            MovementId.New(),
            name,
            movementCategoryId,
            Description.New(description),
            AuditInfo.New(createdBy),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            defaultWorkTargetType,
            laterality,
            allowedWorkTargetTypes,
            technique
        );
    }

    public static Movement NewBuiltIn(
        string name,
        MovementCategory movementCategory,
        Description description,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        User? createdBy = null,
        VisibilityScope? visibilityScope = null,
        MovementTechnique? technique = null)
    {
        var ownership = OwnershipInfo.BuiltIn();

        return new Movement(
            MovementId.New(),
            name,
            movementCategory,
            description,
            AuditInfo.New(createdBy),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            defaultWorkTargetType,
            laterality,
            allowedWorkTargetTypes,
            technique
        );
    }

    public static Movement NewBuiltInWithId(
        MovementId id,
        string name,
        MovementCategory movementCategory,
        Description description,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        User? createdBy = null,
        VisibilityScope? visibilityScope = null,
        MovementTechnique? technique = null)
    {
        var ownership = OwnershipInfo.BuiltIn();

        return new Movement(
            id,
            name,
            movementCategory,
            description,
            AuditInfo.New(createdBy),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            defaultWorkTargetType,
            laterality,
            allowedWorkTargetTypes,
            technique
        );
    }

    public static Movement NewUserCreated(
        string name,
        MovementCategoryId movementCategoryId,
        string? description,
        User owner,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        VisibilityScope? visibilityScope = null,
        MovementTechnique? technique = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(owner);

        var ownership = OwnershipInfo.UserCreated(owner);

        return new Movement(
            MovementId.New(),
            name,
            movementCategoryId,
            Description.New(description),
            AuditInfo.New(createdBy ?? owner),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            defaultWorkTargetType,
            laterality,
            allowedWorkTargetTypes,
            technique
        );
    }

    public static Movement NewUserCreated(
        string name,
        MovementCategory movementCategory,
        Description description,
        User owner,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        VisibilityScope? visibilityScope = null,
        MovementTechnique? technique = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(owner);

        var ownership = OwnershipInfo.UserCreated(owner);

        return new Movement(
            MovementId.New(),
            name,
            movementCategory,
            description,
            AuditInfo.New(createdBy ?? owner),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            defaultWorkTargetType,
            laterality,
            allowedWorkTargetTypes,
            technique
        );
    }

    public static Movement NewCoachCreated(
        string name,
        MovementCategory movementCategory,
        Description description,
        User coach,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality = MovementLaterality.Bilateral,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        VisibilityScope? visibilityScope = null,
        MovementTechnique? technique = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(coach);

        var ownership = OwnershipInfo.CoachCreated(coach);

        return new Movement(
            MovementId.New(),
            name,
            movementCategory,
            description,
            AuditInfo.New(createdBy ?? coach),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            defaultWorkTargetType,
            laterality,
            allowedWorkTargetTypes,
            technique
        );
    }

    public static Movement NewImported(
        string name,
        MovementCategory movementCategory,
        Description description,
        User owner,
        WorkTargetType defaultWorkTargetType,
        MovementLaterality laterality = MovementLaterality.Bilateral,
        IReadOnlyCollection<WorkTargetType>? allowedWorkTargetTypes = null,
        VisibilityScope? visibilityScope = null,
        MovementTechnique? technique = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(owner);

        var ownership = OwnershipInfo.Imported(owner);

        return new Movement(
            MovementId.New(),
            name,
            movementCategory,
            description,
            AuditInfo.New(createdBy ?? owner),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            defaultWorkTargetType,
            laterality,
            allowedWorkTargetTypes,
            technique
        );
    }

    public bool UpdateVisibility(
        VisibilityInfo visibility,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(visibility);

        if (Visibility == visibility)
        {
            return false;
        }

        DataAccessPolicy.ValidateVisibility(
            Ownership.Origin,
            visibility.Scope);

        Visibility = visibility;
        MarkUpdated(changedBy);

        return true;
    }
    
    private void SetName(string name)
    {
        Name = FormatingUtilities.NormalizeName(name);
        NameKey = FormatingUtilities.NormalizeNameKey(name);
    }

    public void Rename(string name, User? changedBy = null)
    {
        if (TrySetName(name))
        {
            MarkUpdated(changedBy);
        }
    }

    private bool TrySetName(string name)
    {
        var normalizedName = FormatingUtilities.NormalizeName(name);
        var normalizedNameKey = FormatingUtilities.NormalizeNameKey(name);

        if (Name == normalizedName && NameKey == normalizedNameKey)
        {
            return false;
        }

        Name = normalizedName;
        NameKey = normalizedNameKey;

        return true;
    }
    
    public void ChangeLaterality(
        MovementLaterality laterality,
        User? changedBy = null)
    {
        if (Laterality == laterality)
        {
            return;
        }

        Laterality = laterality;
        MarkUpdated(changedBy);
    }

    public void ChangeCategory(MovementCategoryId movementCategoryId, User? changedBy = null)
    {
        MovementCategoryId = movementCategoryId;
        MarkUpdated(changedBy);
    }

    public void ChangeDescription(
        string? content,
        LocalizationHelper.Language? languageCode,
        User? changedBy = null)
    {
        Description = Description.ChangeContent(content, languageCode);
        MarkUpdated(changedBy);
    }

    public void RemoveDescription(
        LocalizationHelper.Language? languageCode,
        User? changedBy = null)
    {
        Description = Description.RemoveContent(languageCode);
        MarkUpdated(changedBy);
    }
    
    private static void ValidateTechnique(MovementTechnique? technique)
    {
        if (technique is { } value && !System.Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(technique), technique, "Unknown movement technique.");
        }
    }

    public bool Update(MovementUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (update.WasTechniqueProvided)
        {
            ValidateTechnique(update.Technique);
        }

        var hasChanged = false;

        if (!string.IsNullOrWhiteSpace(update.Name))
        {
            hasChanged = TrySetName(update.Name) || hasChanged;
        }

        if (update.MovementCategoryId.HasValue
            && MovementCategoryId != update.MovementCategoryId.Value)
        {
            MovementCategoryId = update.MovementCategoryId.Value;
            hasChanged = true;
        }
        
        if (update.Laterality.HasValue
            && Laterality != update.Laterality.Value)
        {
            Laterality = update.Laterality.Value;
            hasChanged = true;
        }

        if (update.Description is not null)
        {
            Description = Description.ChangeContent(
                update.Description.Content,
                update.Description.Language);

            hasChanged = true;
        }

        if (update.DefaultWorkTargetType.HasValue)
        {
            if (DefaultWorkTargetType != update.DefaultWorkTargetType.Value)
            {
                SetDefaultWorkTargetType(
                    update.DefaultWorkTargetType.Value,
                    update.UpdatedBy);

                hasChanged = true;
            }
        }

        if (update.AllowedWorkTargetTypes is not null)
        {
            hasChanged |= ReplaceAllowedWorkTargetTypes(update.AllowedWorkTargetTypes);
        }

        if (update.AllowedLoadTargetTypes is not null)
        {
            hasChanged |= ReplaceAllowedLoadTargetTypes(update.AllowedLoadTargetTypes);
        }
        if (update.Aliases is not null)
        {
            hasChanged |= UpdateAliases(update.Aliases);
        }
        
        if (update.EquipmentRequirements is not null)
        {
            hasChanged |= ReplaceEquipments(update.EquipmentRequirements);
        }

        if (update.Muscles is not null)
        {
            hasChanged |= ReplaceMuscles(update.Muscles);
        }

        if (update.Patterns is not null)
        {
            hasChanged |= ReplacePatterns(update.Patterns);
        }

        if (update.PrimaryPattern.HasValue)
        {
            if (PrimaryPattern != update.PrimaryPattern.Value)
            {
                SetPrimaryPattern(update.PrimaryPattern.Value);
                hasChanged = true;
            }
        }
        else if (update.WasPrimaryPatternProvided)
        {
            if (PrimaryPattern is not null)
            {
                ClearPrimaryPattern();
                hasChanged = true;
            }
        }
        else if (update.Patterns is not null)
        {
            var previousPrimaryPattern = PrimaryPattern;

            AutoResolvePrimaryPattern();

            hasChanged |= previousPrimaryPattern != PrimaryPattern;
        }

        if (update.WasTechniqueProvided && Technique != update.Technique)
        {
            Technique = update.Technique;
            hasChanged = true;
        }

        if (update.WasVariantOfProvided)
        {
            hasChanged |= ReplaceVariantOf(update.VariantOfId);
        }

        if (hasChanged)
        {
            MarkUpdated(update.UpdatedBy);
        }

        return hasChanged;
    }
    
    void IAudited.MarkUpdated(User? changedBy)
    {
        MarkUpdated(changedBy);
    }

    void IAudited.MarkDeleted(User? deletedBy)
    {
        MarkDeleted(deletedBy);
    }

    private void MarkUpdated(User? changedBy = null)
    {
        Audit = Audit.MarkUpdated(changedBy);
    }

    private void MarkDeleted(User? deletedBy = null)
    { 
        Audit = Audit.MarkDeleted(deletedBy);
    }
}
