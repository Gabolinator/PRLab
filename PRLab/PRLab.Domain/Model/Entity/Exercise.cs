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

using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.Domain.Model.Entity;

public sealed record Exercise : IAudited, IDescribed, IOwnedData, IVisibilityScoped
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

    public bool HasTechnique(MovementTechnique technique) =>
        steps.Count > 0 && steps.All(step => step.Movement?.Technique == technique);

    public void AddStepEquipmentConfiguration(
        ExerciseStepsId exerciseStepsId,
        EquipmentConfiguration configuration,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        step.AddEquipmentConfiguration(configuration);

        MarkUpdated(changedBy);
    }

    public void ChangeStepEquipmentConfiguration(
        ExerciseStepsId exerciseStepsId,
        EquipmentConfiguration configuration,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        if (step.ChangeEquipmentConfiguration(configuration))
        {
            MarkUpdated(changedBy);
        }
    }

    public void RemoveStepEquipmentConfiguration(
        ExerciseStepsId exerciseStepsId,
        EquipmentId equipmentId,
        User? changedBy = null)
    {
        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        if (step.RemoveEquipmentConfiguration(equipmentId))
        {
            MarkUpdated(changedBy);
        }
    }

    public void ReplaceStepEquipmentConfigurations(
        ExerciseStepsId exerciseStepsId,
        IReadOnlyCollection<EquipmentConfiguration> configurations,
        User? changedBy = null)
    {
        ArgumentNullException.ThrowIfNull(configurations);

        var step = GetStepOrDefault(exerciseStepsId);

        if (step is null)
        {
            return;
        }

        step.ReplaceEquipmentConfigurations(configurations);

        MarkUpdated(changedBy);
    }

    public bool RemoveAlias(string value)
    {
        var valueKey = Alias.GetValueKey(value);
        var relation = aliases.SingleOrDefault(link => link.AliasValueKey == valueKey);

        return relation is not null && aliases.Remove(relation);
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
    VisibilityScope? visibilityScope = null)
{
    ArgumentNullException.ThrowIfNull(owner);

    var ownership = OwnershipInfo.UserCreated(owner);

    return new Exercise(
        ExerciseId.New(),
        name,
        Description.New(description),
        AuditInfo.New(owner),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewUserCreated(
    string name,
    Description description,
    User owner,
    VisibilityScope? visibilityScope = null)
{
    ArgumentNullException.ThrowIfNull(owner);

    var ownership = OwnershipInfo.UserCreated(owner);

    return new Exercise(
        ExerciseId.New(),
        name,
        description,
        AuditInfo.New(owner),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewCoachCreated(
    string name,
    Description description,
    User coach,
    VisibilityScope? visibilityScope = null)
{
    ArgumentNullException.ThrowIfNull(coach);

    var ownership = OwnershipInfo.CoachCreated(coach);

    return new Exercise(
        ExerciseId.New(),
        name,
        description,
        AuditInfo.New(coach),
        ownership,
        VisibilityInfo.FromPreferenceOrDefault(ownership, visibilityScope)
    );
}

public static Exercise NewImported(
    string name,
    Description description,
    User owner,
    VisibilityScope? visibilityScope = null)
{
    ArgumentNullException.ThrowIfNull(owner);

    var ownership = OwnershipInfo.Imported(owner);

    return new Exercise(
        ExerciseId.New(),
        name,
        description,
        AuditInfo.New(owner),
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

    public bool Update(ExerciseUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        var hasChanged = false;

        if (!string.IsNullOrWhiteSpace(update.Name))
        {
            hasChanged = TrySetName(update.Name) || hasChanged;
        }

        if (update.Description is not null)
        {
            Description = Description.ChangeContent(
                update.Description.Content,
                update.Description.Language
            );

            hasChanged = true;
        }

        if (update.Steps is not null)
        {
            ReplaceSteps(update.Steps);
            hasChanged = true;
        }

        if (hasChanged)
        {
            MarkUpdated(update.UpdatedBy);
        }

        return hasChanged;
    }
    
    private void ReplaceSteps(IReadOnlyCollection<ExerciseStepUpdate> updatedSteps)
    {
        var available = steps.ToDictionary(step => step.Id);
        var replacements = new List<(ExerciseSteps? Existing, ExerciseSteps Replacement)>();
        var explicitIds = updatedSteps.Select(step => step.Id).OfType<ExerciseStepsId>().ToHashSet();
        foreach (var update in updatedSteps.OrderBy(step => step.Sequence))
        {
            var existing = update.Id is { } id
                ? available.GetValueOrDefault(id) ?? throw new ArgumentException($"Exercise step '{id}' is not available.")
                : FindMatchingStep(update, available.Values, explicitIds);
            if (existing is not null)
            {
                if (existing.MovementId != update.MovementId)
                {
                    throw new ArgumentException("An existing exercise step cannot change its movement identity.");
                }

                available.Remove(existing.Id);
            }

            var replacement = ExerciseSteps.New(
                Id,
                update.MovementId,
                update.Sequence,
                update.Target,
                update.LoadTarget,
                update.RestBetweenReps,
                update.TransitionAfterStep,
                update.ExecutionDetails,
                update.EquipmentConfigurations ?? existing?.EquipmentConfigurations);
            replacements.Add((existing, replacement));
        }

        steps.RemoveAll(step => available.ContainsKey(step.Id));
        foreach (var (existing, replacement) in replacements)
        {
            if (existing is null)
            {
                steps.Add(replacement);
                continue;
            }

            existing.ChangeSequence(replacement.Sequence);
            existing.ChangeTarget(replacement.Target);
            existing.ChangeLoadTarget(replacement.LoadTarget);
            existing.ChangeRestBetweenReps(replacement.RestBetweenReps);
            existing.ChangeTransitionAfterStep(replacement.TransitionAfterStep);
            existing.ChangeExecutionDetails(replacement.ExecutionDetails);
            existing.ReplaceEquipmentConfigurations(replacement.EquipmentConfigurations);
        }

        ResequenceSteps();
    }

    private static ExerciseSteps? FindMatchingStep(
        ExerciseStepUpdate update,
        IEnumerable<ExerciseSteps> available,
        HashSet<ExerciseStepsId> explicitIds)
    {
        var candidates = available
            .Where(step => step.MovementId == update.MovementId && !explicitIds.Contains(step.Id))
            .ToArray();
        return candidates.FirstOrDefault(step => step.Sequence == update.Sequence)
            ?? (candidates.Length == 1 ? candidates[0] : null);
    }

    public void AddStep(
        ExerciseSteps steps,
        User? changedBy = null,
        int? atSequence = null)
    {
        ArgumentNullException.ThrowIfNull(steps);
        if (steps.ExerciseId != Id || this.steps.Any(step => step.Id == steps.Id))
        {
            throw new ArgumentException("The step must belong to the exercise and have a unique identity.", nameof(steps));
        }

        var targetSequence = NormalizeInsertSequence(atSequence ?? steps.Sequence);

        ShiftStepsFromSequence(targetSequence);

        steps.ChangeSequence(targetSequence);

        this.steps.Add(steps);

        MarkUpdated(changedBy);
    }

    public void AddStep(
        MovementId movementId,
        WorkTarget target,
        LoadTarget? loadTarget = null,
        RestTarget? restBetweenReps = null,
        RestTarget? transitionAfterStep = null,
        RepExecutionDetails? executionDetails = null,
        User? changedBy = null,
        int? atSequence = null,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations = null)
    {
        ArgumentNullException.ThrowIfNull(target);

        var Step = ExerciseSteps.New(
            exerciseId: Id,
            movementId: movementId,
            sequence: GetNextSequence(),
            target: target,
            loadTarget: loadTarget,
            restBetweenReps: restBetweenReps,
            transitionAfterStep: transitionAfterStep,
            executionDetails: executionDetails,
            equipmentConfigurations: equipmentConfigurations
        );

        AddStep(
            Step,
            changedBy,
            atSequence);
    }

    public void AddStep(
        MovementId movementId,
        decimal value,
        WorkTargetType targetType,
        LoadTarget? loadTarget = null,
        RestTarget? restBetweenReps = null,
        RestTarget? transitionAfterStep = null,
        RepExecutionDetails? executionDetails = null,
        User? changedBy = null,
        int? atSequence = null,
        IReadOnlyCollection<EquipmentConfiguration>? equipmentConfigurations = null)
    {
        AddStep(
            movementId: movementId,
            target: WorkTarget.New(value, targetType),
            loadTarget: loadTarget,
            restBetweenReps: restBetweenReps,
            transitionAfterStep: transitionAfterStep,
            executionDetails: executionDetails,
            equipmentConfigurations: equipmentConfigurations,
            changedBy: changedBy,
            atSequence: atSequence);
    }
    
    public void RemoveStep(ExerciseStepsId exerciseStepsId, User? changedBy = null)
    {
        var Step = steps
            .FirstOrDefault(existingStep => existingStep.Id == exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        steps.Remove(Step);
        ResequenceSteps();
        MarkUpdated(changedBy);
    }

    public void MoveStep(
        ExerciseStepsId exerciseStepsId,
        int newSequence,
        User? changedBy = null)
    {
        if (newSequence < 1)
        {
            throw new ArgumentException("Sequence must be greater than zero.");
        }

        var Step = steps
            .FirstOrDefault(Step => Step.Id == exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        steps.Remove(Step);

        var targetIndex = Math.Min(
            newSequence - 1,
            steps.Count
        );

        steps.Insert(
            targetIndex,
            Step
        );

        ResequenceSteps();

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

    public void ChangeStepTarget(
        ExerciseStepsId exerciseStepsId,
        decimal value,
        WorkTargetType targetType,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeTarget(WorkTarget.New(value, targetType));

        MarkUpdated(changedBy);
    }

    public void ChangeStepLoadTarget(
        int sequence,
        LoadTarget loadTarget,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(sequence);

        if (Step is null)
        {
            return;
        }

        Step.ChangeLoadTarget(loadTarget);

        MarkUpdated(changedBy);
    }
    
    public void ChangeStepLoadTarget(
        ExerciseStepsId exerciseStepsId,
        LoadTarget loadTarget,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeLoadTarget(loadTarget);

        MarkUpdated(changedBy);
    }

    public void RemoveStepLoadTarget(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveLoadTarget();

        MarkUpdated(changedBy);
    }

    public void ChangeStepRestBetweenReps(
        ExerciseStepsId exerciseStepsId,
        RestTarget restBetweenReps,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeRestBetweenReps(restBetweenReps);

        MarkUpdated(changedBy);
    }

    public void RemoveStepRestBetweenReps(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveRestBetweenReps();

        MarkUpdated(changedBy);
    }

    public void ChangeStepTransitionAfterStep(
        ExerciseStepsId exerciseStepsId,
        RestTarget transitionAfterStep,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeTransitionAfterStep(transitionAfterStep);

        MarkUpdated(changedBy);
    }

    public void RemoveStepTransitionAfterStep(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveTransitionAfterStep();

        MarkUpdated(changedBy);
    }

    public void ChangeStepExecutionDetails(
        ExerciseStepsId exerciseStepsId,
        RepExecutionDetails executionDetails,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.ChangeExecutionDetails(executionDetails);

        MarkUpdated(changedBy);
    }

    public void RemoveStepExecutionDetails(
        ExerciseStepsId exerciseStepsId,
        User? changedBy = null)
    {
        var Step = GetStepOrDefault(exerciseStepsId);

        if (Step is null)
        {
            return;
        }

        Step.RemoveExecutionDetails();

        MarkUpdated(changedBy);
    }

    private ExerciseSteps? GetStepOrDefault(ExerciseStepsId exerciseStepsId)
    {
        return steps
            .FirstOrDefault(Step => Step.Id == exerciseStepsId);
    }

    private ExerciseSteps? GetStepOrDefault(int exerciseStepSequence)
    {
        return steps
            .FirstOrDefault(Step => Step.Sequence == exerciseStepSequence);
    }

    
    private int GetNextSequence()
    {
        if (steps.Count == 0)
        {
            return 1;
        }

        return steps.Max(Step => Step.Sequence) + 1;
    }
    
    private int NormalizeInsertSequence(int? atSequence)
    {
        var nextSequence = GetNextSequence();

        if (atSequence is null)
        {
            return nextSequence;
        }

        if (atSequence <= 0)
        {
            throw new ArgumentException(
                "Step sequence must be greater than zero.",
                nameof(atSequence));
        }

        if (atSequence > steps.Count)
        {
            return nextSequence;
        }

        return atSequence.Value;
    }

    private void ShiftStepsFromSequence(int sequence)
    {
        foreach (var Step in steps
                     .Where(existingStep => existingStep.Sequence >= sequence)
                     .OrderByDescending(existingStep => existingStep.Sequence))
        {
            Step.ChangeSequence(Step.Sequence + 1);
        }
    }

    private void ResequenceSteps()
    {
        var orderedSteps = steps
            .OrderBy(Step => Step.Sequence)
            .ToList();

        for (var index = 0; index < orderedSteps.Count; index++)
        {
            orderedSteps[index].ChangeSequence(index + 1);
        }
    }
}
