using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Ownership;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Policies;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Exercise : IAudited, IDescribed, IOwnedData, IVisibilityScoped
{
    public ExerciseId Id { get; init; }

    public string Name { get; private set; } = string.Empty;
    
    public string NameKey { get; private set; } = string.Empty;

    private readonly List<ExerciseAlias> aliases = [];

    public IReadOnlyCollection<ExerciseAlias> Aliases => aliases.AsReadOnly();

    public void AddAlias(string value) => AddAlias(Alias.New(value));

    public void AddAlias(Alias alias)
    {
        ArgumentNullException.ThrowIfNull(alias);
        if (aliases.Any(relation => relation.AliasValueKey == alias.ValueKey))
        {
            throw new InvalidOperationException($"Alias '{alias.Value}' already exists for '{Name}'.");
        }

        aliases.Add(ExerciseAlias.New(Id, alias));
    }

    public bool RemoveAlias(string value)
    {
        var valueKey = Alias.GetValueKey(value);
        var relation = aliases.SingleOrDefault(link => link.AliasValueKey == valueKey);

        return relation is not null && aliases.Remove(relation);
    }

    public bool UpdateAliases(IReadOnlyCollection<string> values) => ApplyAliases(ValidateAliases(values));

    private static Dictionary<string, Alias> ValidateAliases(IReadOnlyCollection<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var requested = new Dictionary<string, Alias>(StringComparer.Ordinal);
        foreach (var value in values)
        {
            Alias alias;
            try
            {
                alias = Alias.New(value);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"An alias must have a non-empty normalized value of at most {Alias.MaxValueLength} characters.", "aliases", exception);
            }

            if (!requested.TryAdd(alias.ValueKey, alias))
            {
                throw new ArgumentException($"Alias '{alias.Value}' occurs more than once.", "aliases");
            }
        }

        return requested;
    }

    private bool ApplyAliases(IReadOnlyDictionary<string, Alias> requested)
    {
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

    public Description Description { get; private set; } = null!;
    
    public OwnershipInfo Ownership { get; private set; } = null!;

    public AuditInfo Audit { get; private set; } = null!;
    
    public VisibilityInfo Visibility { get; private set; } = null!;

    private readonly List<ExerciseSteps> steps = [];

    public IReadOnlyCollection<ExerciseSteps> Steps => steps
        .OrderBy(Step => Step.Sequence)
        .ToList();

    private Exercise()
    {
        // EF Core
    }

    private Exercise(
    ExerciseId id,
    string name,
    Description description,
    AuditInfo audit,
    OwnershipInfo ownership,
    VisibilityInfo visibility)
{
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
    Description = description;
    Audit = audit;
    Ownership = ownership;
    Visibility = visibility;
}

public static Exercise NewBuiltInWithId(
    ExerciseId id,
    string name,
    Description description,
    User? createdBy = null,
    VisibilityScope? visibilityScope = null)
{
    var ownership = OwnershipInfo.BuiltIn();

    return new Exercise(
        id,
        name,
        description,
        AuditInfo.New(createdBy),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewBuiltIn(
    string name,
    string? description,
    User? createdBy = null,
    VisibilityScope? visibilityScope = null)
{
    var ownership = OwnershipInfo.BuiltIn();

    return new Exercise(
        ExerciseId.New(),
        name,
        Description.New(description),
        AuditInfo.New(createdBy),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewBuiltIn(
    string name,
    Description description,
    User? createdBy = null,
    VisibilityScope? visibilityScope = null)
{
    var ownership = OwnershipInfo.BuiltIn();

    return new Exercise(
        ExerciseId.New(),
        name,
        description,
        AuditInfo.New(createdBy),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewUserCreated(
    string name,
    string? description,
    User owner,
    VisibilityScope? visibilityScope = null,
        User? createdBy = null)
{
    ArgumentNullException.ThrowIfNull(owner);

    var ownership = OwnershipInfo.UserCreated(owner);

    return new Exercise(
        ExerciseId.New(),
        name,
        Description.New(description),
        AuditInfo.New(createdBy ?? owner),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewUserCreated(
    string name,
    Description description,
    User owner,
    VisibilityScope? visibilityScope = null,
        User? createdBy = null)
{
    ArgumentNullException.ThrowIfNull(owner);

    var ownership = OwnershipInfo.UserCreated(owner);

    return new Exercise(
        ExerciseId.New(),
        name,
        description,
        AuditInfo.New(createdBy ?? owner),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewCoachCreated(
    string name,
    Description description,
    User coach,
    VisibilityScope? visibilityScope = null,
        User? createdBy = null)
{
    ArgumentNullException.ThrowIfNull(coach);

    var ownership = OwnershipInfo.CoachCreated(coach);

    return new Exercise(
        ExerciseId.New(),
        name,
        description,
        AuditInfo.New(createdBy ?? coach),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewImported(
    string name,
    Description description,
    User owner,
    VisibilityScope? visibilityScope = null,
        User? createdBy = null)
{
    ArgumentNullException.ThrowIfNull(owner);

    var ownership = OwnershipInfo.Imported(owner);

    return new Exercise(
        ExerciseId.New(),
        name,
        description,
        AuditInfo.New(createdBy ?? owner),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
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

    public static Exercise FromMovementUserCreated(
        Movement movement,
        decimal value,
        WorkTargetType targetType,
        User owner,
        LoadTarget? loadTarget = null,
        RestTarget? restBetweenReps = null,
        RestTarget? transitionAfterStep = null,
        RepExecutionDetails? executionDetails = null,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations = null)
    {
        ArgumentNullException.ThrowIfNull(movement);
        ArgumentNullException.ThrowIfNull(owner);

        var exercise = NewUserCreated(
            name: movement.Name,
            description: movement.Description.Copy(),
            owner: owner,
            visibilityScope: movement.Visibility.Scope);

        exercise.AddStep(
            movementId: movement.Id,
            target: WorkTarget.New(value, targetType),
            loadTarget: loadTarget,
            restBetweenReps: restBetweenReps,
            transitionAfterStep: transitionAfterStep,
            executionDetails: executionDetails,
            equipmentConfigurations: equipmentConfigurations,
            movement: movement,
            changedBy: owner);

        return exercise;
    }

    public static Exercise FromMovementBuiltIn(Movement movement) => FromMovementBuiltIn(movement, null);

    public static Exercise FromMovementBuiltIn(
        Movement movement,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations)
    {
        ArgumentNullException.ThrowIfNull(movement);

        var exercise = NewBuiltIn(
            movement.Name,
            movement.Description.Copy());

        var targetType = movement.DefaultWorkTargetType;

        exercise.AddStep(
            movementId: movement.Id,
            target: WorkTarget.FromDefaultWorkType(targetType),
            loadTarget: LoadTarget.FromMovement(movement),
            equipmentConfigurations: equipmentConfigurations);

        return exercise;
    }

    public static Exercise FromMovementBuiltIn(
        Movement movement,
        decimal value,
        WorkTargetType targetType,
        User? createdBy = null,
        LoadTarget? loadTarget = null,
        RestTarget? restBetweenReps = null,
        RestTarget? transitionAfterStep = null,
        RepExecutionDetails? executionDetails = null,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations = null)
    {
        ArgumentNullException.ThrowIfNull(movement);

        var exercise = NewBuiltIn(
            name: movement.Name,
            description: movement.Description.Copy(),
            createdBy: createdBy);

        exercise.AddStep(
            movementId: movement.Id,
            target: WorkTarget.New(value, targetType),
            loadTarget: loadTarget,
            restBetweenReps: restBetweenReps,
            transitionAfterStep: transitionAfterStep,
            executionDetails: executionDetails,
            equipmentConfigurations: equipmentConfigurations,
            movement: movement,
            changedBy: createdBy);

        return exercise;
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

    public bool Update(ExerciseUpdate update, Func<MovementId, Movement?>? resolveMovement = null)
    {
        ArgumentNullException.ThrowIfNull(update);

        var updatedAliases = update.Aliases is not null ? ValidateAliases(update.Aliases) : null;
        var hasChanged = false;

        if (update.Steps is not null)
        {
            ReplaceSteps(update.Steps, resolveMovement);
            hasChanged = true;
        }

        if (!string.IsNullOrWhiteSpace(update.Name))
        {
            hasChanged = TrySetName(update.Name) || hasChanged;
        }

        if (update.Description is not null)
        {
            Description = Description.ChangeContent(update.Description.Content, update.Description.Language);
            hasChanged = true;
        }

        if (updatedAliases is not null)
        {
            hasChanged = ApplyAliases(updatedAliases) || hasChanged;
        }

        if (hasChanged)
        {
            MarkUpdated(update.UpdatedBy);
        }

        return hasChanged;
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

    public void MarkUpdated(User? changedBy = null)
    {
        Audit = Audit.MarkUpdated(changedBy);
    }

    public void MarkDeleted(User? deletedBy = null)
    {
        Audit = Audit.MarkDeleted(deletedBy);
    }

    void IAudited.MarkUpdated(User? changedBy)
    {
        MarkUpdated(changedBy);
    }

    void IAudited.MarkDeleted(User? deletedBy)
    {
        MarkDeleted(deletedBy);
    }

}
