using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Exercise;
using PRLab.Management.Web.Models.Forms.Movement;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class ExerciseMapper
{
    public static ExerciseGetDTO WithVisibility(ExerciseGetDTO exercise, VisibilityScope visibility)
    {
        var copy = new ExerciseGetDTO();
        CopyFields(exercise, copy);
        copy.Visibility = visibility;
        return copy;
    }

    private static partial void CopyFields(ExerciseGetDTO source, ExerciseGetDTO target);

    public static ExerciseFormModel FromExercise(ExerciseGetDTO exercise) => new()
    {
        Id = exercise.Id,
        Name = exercise.Name,
        Description = DescriptionMapper.DescriptionContent(exercise.Description),
        RequiresDescription = DescriptionMapper.HasDescription(exercise.Description),
        Visibility = exercise.Visibility,
        Aliases = [..exercise.Aliases ?? []],
        Steps = (exercise.Blocks ?? []).OrderBy(step => step.Sequence).Select(FromStep).ToList()
    };

    [MapperIgnoreSource(nameof(ExerciseFormModel.Id))]
    [MapperIgnoreSource(nameof(ExerciseFormModel.RequiresDescription))]
    [MapProperty(nameof(ExerciseFormModel.Name), nameof(ExercisePostDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(ExerciseFormModel.Description), nameof(ExercisePostDTO.Descriptor), Use = nameof(@DescriptionMapper.CreateDescription))]
    [MapProperty(nameof(ExerciseFormModel.Steps), nameof(ExercisePostDTO.Steps), Use = nameof(CreateSteps))]
    public static partial ExercisePostDTO ToCreateDto(ExerciseFormModel model);

    [MapperIgnoreSource(nameof(ExerciseFormModel.Id))]
    [MapperIgnoreSource(nameof(ExerciseFormModel.RequiresDescription))]
    [MapperIgnoreSource(nameof(ExerciseFormModel.Visibility))]
    [MapProperty(nameof(ExerciseFormModel.Name), nameof(ExercisePutDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(ExerciseFormModel.Description), nameof(ExercisePutDTO.Description), Use = nameof(@DescriptionMapper.UpdateDescription))]
    [MapProperty(nameof(ExerciseFormModel.Steps), nameof(ExercisePutDTO.Blocks), Use = nameof(UpdateSteps))]
    public static partial ExercisePutDTO ToUpdateDto(ExerciseFormModel model);

    private static ExerciseStepFormModel FromStep(ExerciseStepGetDTO step) => new()
    {
        Id = step.Id,
        Movement = new MovementReference(step.Movement.Id, step.Movement.Name),
        TargetType = step.Target.TargetType, WorkValue = step.Target.Value, Scope = step.Target.Scope,
        SideExecution = step.SideExecution,
        MeasurementTargets = (step.MeasurementTargets ?? []).ToList(),
        Load = FromLoad(step.LoadTarget),
        RestBetweenReps = FromRest(step.RestBetweenReps),
        TransitionAfterStep = FromRest(step.TransitionAfterBlock),
        Eccentric = FromPhase(step.ExecutionDetails?.Eccentric),
        Concentric = FromPhase(step.ExecutionDetails?.Concentric),
        ExecutionIntent = step.ExecutionDetails?.Intent,
        Positions = (step.ExecutionDetails?.PositionExecutions ?? []).Select(position => new ExercisePositionFormModel
        {
            PositionId = position.PositionId, Intent = position.Intent, DurationSeconds = position.DurationSeconds
        }).ToList(),
        Equipment = (step.EquipmentConfigurations ?? []).Select(item => new ExerciseEquipmentFormModel
        {
            EquipmentId = item.EquipmentId, Quantity = item.Quantity, IsQuantityFixed = item.IsQuantityFixed,
            Usage = item.Usage, MeasurementType = item.Measurement?.Type, MeasurementValue = item.Measurement?.Value,
            MeasurementUnit = item.Measurement?.Unit
        }).ToList(),
        Assistance = (step.AssistanceConfigurations ?? []).Select(item => new ExerciseAssistanceFormModel
        {
            Mechanism = item.Mechanism, Effect = item.Effect, EquipmentId = item.EquipmentId, Instructions = item.Instructions
        }).ToList()
    };

    private static ExerciseLoadFormModel FromLoad(LoadTargetGetDTO? load) => load is null ? new() : new()
    {
        Type = load.Type, Value = load.Value, Unit = load.Unit, ReferenceRepMax = load.ReferenceRepMax,
        ReferenceKind = load.LoadReference?.Kind, ReferenceId = load.LoadReference?.ExerciseId ?? load.LoadReference?.MovementId,
        ReferenceName = load.LoadReference?.Name
    };

    private static ExerciseRestFormModel FromRest(RestTargetGetDTO? rest) => rest is null ? new() : new()
    {
        Policy = rest.Policy, Seconds = rest.Seconds, MinimumSeconds = rest.MinimumSeconds, MaximumSeconds = rest.MaximumSeconds
    };

    private static ExercisePhaseFormModel FromPhase(RepPhaseExecutionDetailsDTO? phase) =>
        new() { Intent = phase?.Intent, DurationSeconds = phase?.DurationSeconds };

    private static ICollection<ExerciseStepPostDTO> CreateSteps(List<ExerciseStepFormModel> steps) =>
        steps.Select((step, index) => new ExerciseStepPostDTO
        {
            MovementId = step.Movement!.Id, Sequence = index + 1,
            Target = new() { TargetType = step.TargetType, Value = step.WorkValue!.Value, Scope = step.Scope },
            SideExecution = step.SideExecution,
            MeasurementTargets = step.MeasurementTargets,
            LoadTarget = ToLoad(step.Load),
            RestBetweenReps = ToRest(step.RestBetweenReps),
            TransitionAfterStep = ToRest(step.TransitionAfterStep),
            ExecutionDetails = ToExecution(step),
            EquipmentConfigurations = ToEquipment(step),
            AssistanceConfigurations = ToAssistance(step)
        }).ToList();

    private static ICollection<ExerciseStepPutDTO> UpdateSteps(List<ExerciseStepFormModel> steps) =>
        steps.Select((step, index) =>
        {
            var dto = new ExerciseStepPutDTO
            {
                Id = step.Id, MovementId = step.Movement!.Id, Sequence = index + 1,
                Target = new() { TargetType = step.TargetType, Value = step.WorkValue!.Value, Scope = step.Scope },
                SideExecution = step.SideExecution,
                MeasurementTargets = step.MeasurementTargets,
                LoadTarget = ToUpdateLoad(ToLoad(step.Load)),
                RestBetweenReps = ToUpdateRest(ToRest(step.RestBetweenReps)),
                TransitionAfterStep = ToUpdateRest(ToRest(step.TransitionAfterStep)),
                ExecutionDetails = ToExecution(step),
                EquipmentConfigurations = ToEquipment(step),
                AssistanceConfigurations = ToAssistance(step)
            };
            if (dto.ExecutionDetails is null) dto.ClearExecutionDetails();
            if (dto.SideExecution is null) dto.ClearSideExecution();

            return dto;
        }).ToList();


    private static LoadTargetPostDTO ToLoad(ExerciseLoadFormModel load) => new()
    {
        Type = load.Type,
        Value = load.RequiresValue ? load.Value : null,
        Unit = load.Units.Count > 0 ? load.Unit : null,
        ReferenceRepMax = load.Type == LoadTargetType.PercentageOfOneRepMax ? 1 : load.RequiresRepMax ? load.ReferenceRepMax : null,
        LoadReference = load.AllowsReference && load.ReferenceKind is { } kind ? new()
        {
            Kind = kind,
            ExerciseId = kind == LoadReferenceKind.Exercise ? load.ReferenceId : null,
            MovementId = kind == LoadReferenceKind.Movement ? load.ReferenceId : null,
            Name = kind == LoadReferenceKind.Named ? StringNormalization.NormalizeOptionalText(load.ReferenceName) : null
        } : null
    };

    private static partial LoadTargetPutDTO ToUpdateLoad(LoadTargetPostDTO source);

    private static RestTargetPostDTO ToRest(ExerciseRestFormModel rest) => new()
    {
        Policy = rest.Policy,
        Seconds = rest.HasSeconds ? rest.Seconds : null,
        MinimumSeconds = rest.Policy == RestPolicy.Range ? rest.MinimumSeconds : null,
        MaximumSeconds = rest.Policy == RestPolicy.Range ? rest.MaximumSeconds : null
    };

    private static partial RestTargetPutDTO ToUpdateRest(RestTargetPostDTO source);

    private static RepPhaseExecutionDetailsDTO? ToPhase(ExercisePhaseFormModel phase) =>
        phase.Intent is null && phase.DurationSeconds is null ? null :
            new() { Intent = phase.Intent, DurationSeconds = phase.DurationSeconds };

    private static RepExecutionDetailsDTO? ToExecution(ExerciseStepFormModel step)
    {
        var eccentric = ToPhase(step.Eccentric);
        var concentric = ToPhase(step.Concentric);
        var intent = StringNormalization.NormalizeOptionalText(step.ExecutionIntent);
        if (eccentric is null && concentric is null && intent is null && step.Positions.Count == 0) return null;
        return new()
        {
            Eccentric = eccentric, Concentric = concentric, Intent = intent,
            PositionExecutions = step.Positions.Select(position => new RepPositionExecutionDetailsDTO
            {
                PositionId = position.PositionId!.Value, Intent = position.Intent, DurationSeconds = position.DurationSeconds
            }).ToList()
        };
    }

    private static ICollection<EquipmentConfigurationDTO> ToEquipment(ExerciseStepFormModel step) =>
        step.Equipment.Select(item => new EquipmentConfigurationDTO
        {
            EquipmentId = item.EquipmentId!.Value, Quantity = item.Quantity, IsQuantityFixed = item.IsQuantityFixed, Usage = item.Usage,
            Measurement = item.MeasurementType is { } type ? new()
            {
                Type = type, Value = item.MeasurementValue!.Value, Unit = item.MeasurementUnit!.Value
            } : null
        }).ToList();

    private static ICollection<AssistanceConfiguration> ToAssistance(ExerciseStepFormModel step) =>
        step.Assistance.Select(item => new AssistanceConfiguration
        {
            Mechanism = item.Mechanism, Effect = item.Effect, EquipmentId = item.EquipmentId,
            Instructions = StringNormalization.NormalizeOptionalText(item.Instructions)
        }).ToList();
}
