using System.ComponentModel.DataAnnotations;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Movement;

namespace PRLab.Management.Web.Models.Forms.Exercise;

public sealed record ExerciseFormModel : IValidatableObject
{
    public Guid? Id { get; init; }
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool RequiresDescription { get; init; }
    public VisibilityScope Visibility { get; set; } = VisibilityScope.Private;
    public List<string> Aliases { get; set; } = [];
    public List<ExerciseStepFormModel> Steps { get; set; } = [new()];

    public ExerciseFormModel Copy() => this with
    {
        Aliases = [..Aliases],
        Steps = Steps.Select(step => step.Copy()).ToList()
    };

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name) || StringNormalization.NormalizeNameKey(Name).Length is 0 or > 150)
            yield return new("Name must have a non-empty normalized value.", [nameof(Name)]);
        var length = Description?.Trim().Length ?? 0;
        if ((RequiresDescription || length > 0) && length is < 3 or > 1024)
            yield return new("Description must contain between 3 and 1024 characters.", [nameof(Description)]);
        if (Aliases.Any(alias => string.IsNullOrWhiteSpace(alias) || alias.Trim().Length > 256 ||
                string.IsNullOrEmpty(StringNormalization.NormalizeNameKey(alias))) ||
            Aliases.Select(StringNormalization.NormalizeNameKey).Distinct(StringComparer.Ordinal).Count() != Aliases.Count)
            yield return new("Aliases must have distinct non-empty normalized values of at most 256 characters.", [nameof(Aliases)]);
        if (Steps.Count == 0)
            yield return new("At least one exercise step is required.", [nameof(Steps)]);
        for (var index = 0; index < Steps.Count; index++)
        {
            foreach (var error in Steps[index].Validate())
                yield return new($"Step {index + 1}: {error}", [nameof(Steps)]);
        }
    }
}

public sealed record ExerciseStepFormModel
{
    public Guid Key { get; init; } = Guid.NewGuid();
    public Guid? Id { get; init; }
    public MovementReference? Movement { get; set; }
    public WorkTargetType TargetType { get; set; } = WorkTargetType.Repetitions;
    public double? WorkValue { get; set; } = 1;
    public WorkTargetScope Scope { get; set; }
    public LateralityExecution? SideExecution { get; set; }
    public List<MeasurementTarget> MeasurementTargets { get; set; } = [];
    public ExerciseLoadFormModel Load { get; set; } = new();
    public ExerciseRestFormModel RestBetweenReps { get; set; } = new();
    public ExerciseRestFormModel TransitionAfterStep { get; set; } = new();
    public ExercisePhaseFormModel Eccentric { get; set; } = new();
    public ExercisePhaseFormModel Concentric { get; set; } = new();
    public string? ExecutionIntent { get; set; }
    public List<ExercisePositionFormModel> Positions { get; set; } = [];
    public List<ExerciseEquipmentFormModel> Equipment { get; set; } = [];
    public List<ExerciseAssistanceFormModel> Assistance { get; set; } = [];

    public ExerciseStepFormModel Copy() => this with
    {
        MeasurementTargets = System.Text.Json.JsonSerializer.Deserialize<List<MeasurementTarget>>(System.Text.Json.JsonSerializer.Serialize(MeasurementTargets))!,
        Load = Load with { },
        RestBetweenReps = RestBetweenReps with { },
        TransitionAfterStep = TransitionAfterStep with { },
        Eccentric = Eccentric with { },
        Concentric = Concentric with { },
        Positions = Positions.Select(item => item with { }).ToList(),
        Equipment = Equipment.Select(item => item with { }).ToList(),
        Assistance = Assistance.Select(item => item with { }).ToList()
    };

    public IEnumerable<string> Validate()
    {
        if (Movement is null || Movement.Id == Guid.Empty) yield return "Select a movement.";
        if (TargetType == WorkTargetType.Unspecified || !Enum.IsDefined(TargetType)) yield return "Select a valid work target.";
        if (WorkValue is null or <= 0 || !double.IsFinite(WorkValue.Value)) yield return "Work target must be positive.";
        if (!PRLab.Management.Web.Models.Forms.Workout.WorkoutFormValidation.ValidMeasurementTargets(MeasurementTargets)) yield return "Enter valid, distinct measurement targets.";
        foreach (var error in Load.Validate()) yield return error;
        if (!RestBetweenReps.IsValid) yield return "Rest between repetitions is incomplete or invalid.";
        if (!TransitionAfterStep.IsValid) yield return "Transition rest is incomplete or invalid.";
        if (Eccentric.DurationSeconds is < 0 || Concentric.DurationSeconds is < 0)
            yield return "Phase durations cannot be negative.";
        if (ExecutionIntent?.Trim().Length > 500) yield return "Execution intent must contain at most 500 characters.";
        if (Positions.Any(position => position.PositionId is null || position.DurationSeconds is <= 0))
            yield return "Select each execution position and enter a positive duration if applicable.";
        if (Positions.Select(position => position.PositionId).Distinct().Count() != Positions.Count)
            yield return "Execution positions must be unique.";
        if (Equipment.Any(item => !item.IsValid)) yield return "Complete each equipment configuration with valid quantity and measurement.";
        if (Equipment.Select(item => item.EquipmentId).Distinct().Count() != Equipment.Count)
            yield return "Equipment configurations must be unique.";
        if (Assistance.Any(item => !item.IsValid)) yield return "Complete each assistance configuration.";
        if (Assistance.Select(item => (item.Mechanism, item.Effect, item.EquipmentId, Instructions: StringNormalization.NormalizeOptionalText(item.Instructions))).Distinct().Count() != Assistance.Count)
            yield return "Assistance configurations must be unique.";
    }

    public IEnumerable<LateralityExecution> AllowedSides(MovementGetDTO? movement) =>
        PRLab.Management.Web.Models.Forms.Workout.WorkoutFormValidation.AllowedSides(Scope)
            .Where(side => movement?.Laterality != MovementLaterality.Bilateral || side == LateralityExecution.NotApplicable);

    public IEnumerable<Guid> EffectiveEquipmentIds(MovementGetDTO? movement)
    {
        var explicitIds = Equipment.Where(item => item.EquipmentId.HasValue).Select(item => item.EquipmentId!.Value);
        var requiredIds = (movement?.EquipmentRequirements ?? [])
            .Where(requirement => requirement.Kind == EquipmentRequirementKind.RequiredGroup && requirement.Options?.Count == 1)
            .SelectMany(requirement => requirement.Options.Select(option => option.Id));
        return explicitIds.Concat(requiredIds).Distinct();
    }

    public IEnumerable<string> ValidateReferences(MovementGetDTO? movement, IReadOnlyCollection<EquipmentGetDTO> equipments)
    {
        if (SideExecution is { } side && !AllowedSides(movement).Contains(side))
            yield return "Side execution must be compatible with the work target scope and movement laterality.";
        if (movement is not null)
        {
            foreach (var position in Positions)
            {
                var match = movement.ExecutionPositions?.FirstOrDefault(option => option.Id == position.PositionId);
                if (match is null || !(position.Intent == RepPositionExecutionIntent.Pause ? match.SupportsPause : match.SupportsIsometricHold))
                    yield return "Each execution position must belong to the selected movement and support its instruction.";
            }

            if ((movement.EquipmentRequirements ?? []).Any(requirement => requirement.Kind == EquipmentRequirementKind.RequiredGroup &&
                    (requirement.Options ?? []).Count(option => Equipment.Any(item => item.EquipmentId == option.Id)) > 1))
                yield return "Select at most one equipment option from each required movement group.";

            var effectiveEquipment = EffectiveEquipmentIds(movement).ToHashSet();
            if (Assistance.Any(item => item.EquipmentId is { } id && !effectiveEquipment.Contains(id)))
                yield return "Assistance equipment must be part of the step's effective equipment.";
        }

        foreach (var item in Equipment.Where(item => item.MeasurementType.HasValue))
        {
            var equipment = equipments.FirstOrDefault(option => option.Id == item.EquipmentId);
            if (equipment?.SupportedConfigurationTypes is { } supported && !supported.Contains(item.MeasurementType!.Value))
                yield return $"'{equipment.Name}' does not support the selected measurement type.";
        }
    }
}

public sealed record ExerciseLoadFormModel
{
    public LoadTargetType Type { get; set; }
    public double? Value { get; set; }
    public LoadUnit? Unit { get; set; }
    public int? ReferenceRepMax { get; set; }
    public LoadReferenceKind? ReferenceKind { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? ReferenceName { get; set; }

    public bool RequiresValue => Type is not (LoadTargetType.None or LoadTargetType.BodyWeight);
    public bool AllowsReference => Type is LoadTargetType.RepMax or LoadTargetType.PercentageOfOneRepMax;
    public bool RequiresRepMax => Type == LoadTargetType.RepMax && Unit == LoadUnit.Percent;
    public IReadOnlyList<LoadUnit> Units => Type switch
    {
        LoadTargetType.ExternalLoad or LoadTargetType.AddedBodyWeightLoad or LoadTargetType.AssistedBodyWeight =>
            [LoadUnit.Kilogram, LoadUnit.Pound, LoadUnit.Percent, LoadUnit.Level],
        LoadTargetType.ResistanceBand => [LoadUnit.Level, LoadUnit.Kilogram, LoadUnit.Pound],
        LoadTargetType.MachineSetting => [LoadUnit.Level],
        LoadTargetType.PercentageOfOneRepMax => [LoadUnit.Percent],
        LoadTargetType.RepMax => [LoadUnit.RM, LoadUnit.Percent],
        _ => []
    };

    public void ChangeType(LoadTargetType type)
    {
        Type = type;
        Value = null;
        Unit = Units.Count > 0 ? Units[0] : null;
        ReferenceRepMax = null;
        ReferenceKind = null;
        ReferenceId = null;
        ReferenceName = null;
    }

    public IEnumerable<string> Validate()
    {
        if (!RequiresValue) yield break;
        if (Value is not { } value || !double.IsFinite(value) || value < 0)
        {
            yield return "Enter a valid load value.";
            yield break;
        }

        if (Units.Count > 0 && (Unit is null || !Units.Contains(Unit.Value))) yield return "Select a valid load unit.";
        if (Type is LoadTargetType.AddedBodyWeightLoad or LoadTargetType.AssistedBodyWeight or LoadTargetType.ResistanceBand
            or LoadTargetType.PercentageOfOneRepMax or LoadTargetType.RepMax && value <= 0)
            yield return "This load must be positive.";
        if ((Type == LoadTargetType.PercentageOfOneRepMax || Type == LoadTargetType.RepMax && Unit == LoadUnit.Percent) && value > 100)
            yield return "Percentage of rep max cannot exceed 100.";
        if (Type == LoadTargetType.RateOfPerceivedExertion && value > 10) yield return "RPE must be between 0 and 10.";
        if ((Type is LoadTargetType.MachineSetting or LoadTargetType.RepsInReserve || Type == LoadTargetType.RepMax && Unit == LoadUnit.RM)
            && value != Math.Truncate(value)) yield return "This load must be a whole number.";
        if (RequiresRepMax && ReferenceRepMax is null or <= 0) yield return "Enter a positive reference rep max.";
        if (AllowsReference && ReferenceKind is LoadReferenceKind.Exercise or LoadReferenceKind.Movement && ReferenceId is null)
            yield return "Select a load reference.";
        if (AllowsReference && ReferenceKind == LoadReferenceKind.Named && (string.IsNullOrWhiteSpace(ReferenceName) || ReferenceName.Trim().Length > 200))
            yield return "Enter a reference name of at most 200 characters.";
    }
}

public sealed record ExerciseRestFormModel
{
    public RestPolicy Policy { get; set; }
    public int? Seconds { get; set; }
    public int? MinimumSeconds { get; set; }
    public int? MaximumSeconds { get; set; }
    public bool HasSeconds => Policy is RestPolicy.Fixed or RestPolicy.NoMoreThan or RestPolicy.AtLeast;
    public bool IsValid => HasSeconds ? Seconds is >= 0 : Policy != RestPolicy.Range ||
        MinimumSeconds is >= 0 && MaximumSeconds is >= 0 && MinimumSeconds <= MaximumSeconds;
}

public sealed record ExercisePhaseFormModel
{
    public RepPhaseExecutionIntent? Intent { get; set; }
    public int? DurationSeconds { get; set; }
}

public sealed record ExercisePositionFormModel
{
    public Guid Key { get; init; } = Guid.NewGuid();
    public Guid? PositionId { get; set; }
    public RepPositionExecutionIntent Intent { get; set; }
    public int? DurationSeconds { get; set; }
}

public sealed record ExerciseEquipmentFormModel
{
    public Guid Key { get; init; } = Guid.NewGuid();
    public Guid? EquipmentId { get; set; }
    public int? Quantity { get; set; }
    public bool IsQuantityFixed { get; set; }
    public EquipmentUsage? Usage { get; set; }
    public EquipmentConfigurationType? MeasurementType { get; set; }
    public double? MeasurementValue { get; set; }
    public EquipmentMeasurementUnit? MeasurementUnit { get; set; }
    public IReadOnlyList<EquipmentMeasurementUnit> Units => MeasurementType switch
    {
        EquipmentConfigurationType.Height or EquipmentConfigurationType.Length => [EquipmentMeasurementUnit.Centimeters, EquipmentMeasurementUnit.Inches],
        EquipmentConfigurationType.Angle => [EquipmentMeasurementUnit.Degrees],
        EquipmentConfigurationType.Resistance => [EquipmentMeasurementUnit.Kilograms, EquipmentMeasurementUnit.Pounds],
        _ => []
    };
    public bool IsValid => EquipmentId is not null && Quantity is not <= 0 && (!IsQuantityFixed || Quantity is > 0)
        && (MeasurementType is null || MeasurementValue is > 0 && double.IsFinite(MeasurementValue.Value) &&
            MeasurementUnit is { } unit && Units.Contains(unit));
}

public sealed record ExerciseAssistanceFormModel
{
    public Guid Key { get; init; } = Guid.NewGuid();
    public AssistanceMechanism Mechanism { get; set; }
    public AssistanceEffect Effect { get; set; }
    public Guid? EquipmentId { get; set; }
    public string? Instructions { get; set; }
    public bool IsValid => (Mechanism != AssistanceMechanism.Equipment || EquipmentId is not null)
        && (Mechanism != AssistanceMechanism.Partner || EquipmentId is null) && (Instructions?.Trim().Length ?? 0) <= 1000;
}



