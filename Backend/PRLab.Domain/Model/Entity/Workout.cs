using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Ownership;
using PRLab.Domain.Model.Value.Prescription.Common;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Policies;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Workout : IAudited, IDescribed, IOwnedData, IVisibilityScoped, IImportable
{
    public WorkoutId Id { get; init; }

    public string Name { get; private set; } = string.Empty;

    public string NameKey { get; private set; } = string.Empty;
    
    public EstimatedDuration? EstimatedDuration { get; private set; } //do we compute it from the child ? 

    public Description Description { get; private set; } = null!;

    public OwnershipInfo Ownership { get; private set; } = null!;

    public ImportProvenance? Provenance { get; private set; }

    public AuditInfo Audit { get; private set; } = null!;
    
    public VisibilityInfo Visibility { get; private set; } = null!;

    private readonly List<WorkoutBlockAssignment> blocks = [];

    public IReadOnlyCollection<WorkoutBlockAssignment> Blocks => blocks
        .OrderBy(block => block.Sequence)
        .ToList();

    private Workout()
    {
        // EF Core
    }

    private Workout(
        WorkoutId id,
        string name,
        Description description,
        AuditInfo audit,
        OwnershipInfo ownership,
        VisibilityInfo visibility,
        ImportProvenance? provenance = null)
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

        if (provenance is not null && ownership.Origin != DataOrigin.Imported)
        {
            throw new ArgumentException(
                "Import provenance can only be assigned to imported workouts.",
                nameof(provenance));
        }

        Id = id;
        SetName(name);
        Description = description;
        Audit = audit;
        Ownership = ownership;
        Visibility = visibility;
        Provenance = provenance;
    }

    public static Workout NewBuiltIn(
        string name,
        string? description,
        User? createdBy = null,
        VisibilityScope? visibilityScope = null)
    {
        var ownership = OwnershipInfo.BuiltIn();

        return new Workout(
            WorkoutId.New(),
            name,
            Description.New(description),
            AuditInfo.New(createdBy),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
        );
    }

    public static Workout NewBuiltIn(
        string name,
        Description description,
        User? createdBy = null,
        VisibilityScope? visibilityScope = null)
    {
        var ownership = OwnershipInfo.BuiltIn();

        return new Workout(
            WorkoutId.New(),
            name,
            description,
            AuditInfo.New(createdBy),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
        );
    }

    public static Workout NewBuiltInWithId(
        WorkoutId id,
        string name,
        Description description,
        User createdBy,
        VisibilityScope? visibilityScope = null)
    {
        var ownership = OwnershipInfo.BuiltIn();

        return new Workout(
            id,
            name,
            description,
            AuditInfo.New(createdBy),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
        );
    }

    public static Workout NewUserCreated(
        string name,
        string? description,
        User owner,
        VisibilityScope? visibilityScope = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(owner);

        var ownership = OwnershipInfo.UserCreated(owner);

        return new Workout(
            WorkoutId.New(),
            name,
            Description.New(description),
            AuditInfo.New(createdBy ?? owner),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
        );
    }

    public static Workout NewUserCreated(
        string name,
        Description description,
        User owner,
        VisibilityScope? visibilityScope = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(owner);

        var ownership = OwnershipInfo.UserCreated(owner);

        return new Workout(
            WorkoutId.New(),
            name,
            description,
            AuditInfo.New(createdBy ?? owner),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
        );
    }

    public static Workout NewCoachCreated(
        string name,
        Description description,
        User coach,
        VisibilityScope? visibilityScope = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(coach);

        var ownership = OwnershipInfo.CoachCreated(coach);

        return new Workout(
            WorkoutId.New(),
            name,
            description,
            AuditInfo.New(createdBy ?? coach),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
        );
    }

    public static Workout NewImported(
        string name,
        Description description,
        User owner,
        ImportProvenance provenance,
        VisibilityScope? visibilityScope = null,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(provenance);

        var ownership = OwnershipInfo.Imported(owner);

        return new Workout(
            WorkoutId.New(),
            name,
            description,
            AuditInfo.New(createdBy ?? owner),
            ownership,
            VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope),
            provenance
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

    public void Rename(string name, User? changedBy = null)
    {
        if (TrySetName(name))
        {
            MarkUpdated(changedBy);
        }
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

    private void SetName(string name)
    {
        Name = FormatingUtilities.NormalizeName(name);
        NameKey = FormatingUtilities.NormalizeNameKey(name);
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

    public void ChangeEstimatedDuration(
        EstimatedDuration estimatedDuration,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(estimatedDuration);

        if (EstimatedDuration == estimatedDuration)
        {
            return;
        }

        EstimatedDuration = estimatedDuration;
        MarkUpdated(changedBy);
    }

    public void RemoveEstimatedDuration(User? changedBy = null)
    {
        if (EstimatedDuration is null)
        {
            return;
        }

        EstimatedDuration = null;
        MarkUpdated(changedBy);
    }

    public void RecalculateEstimatedDuration(User? changedBy = null)
    {
        var estimatedDuration = WorkoutDurationCalculator.EstimateBlockDuration(this);

        if (estimatedDuration is null || EstimatedDuration == estimatedDuration)
        {
            return;
        }

        EstimatedDuration = estimatedDuration;
        MarkUpdated(changedBy);
    }

    public bool Update(WorkoutUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        var hasChanged = false;

        if (!string.IsNullOrWhiteSpace(update.Name))
        {
            hasChanged = TrySetName(update.Name) || hasChanged;
        }

        if (update.ClearDescription)
        {
            RemoveDescription((LocalizationHelper.Language?)null, update.UpdatedBy);
            hasChanged = true;
        }
        else if (update.Description is not null)
        {
            Description = Description.ChangeContent(
                update.Description.Content,
                update.Description.Language);

            hasChanged = true;
        }

        if (update.WasEstimatedDurationProvided)
        {
            if (update.EstimatedDuration is null)
            {
                RemoveEstimatedDuration();
            }
            else
            {
                ChangeEstimatedDuration(update.EstimatedDuration);
            }

            hasChanged = true;
        }

        if (update.Blocks is not null)
        {
            ReplaceBlocks(update.Blocks);
            hasChanged = true;
        }

        if (hasChanged)
        {
            MarkUpdated(update.UpdatedBy);
        }

        return hasChanged;
    }
}
