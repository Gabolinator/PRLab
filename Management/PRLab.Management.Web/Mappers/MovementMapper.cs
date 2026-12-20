using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Movement;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class MovementMapper
{
    public static MovementGetDTO WithVisibility(MovementGetDTO movement, VisibilityScope visibility)
    {
        var copy = new MovementGetDTO();
        CopyFields(movement, copy);
        copy.Visibility = visibility;
        return copy;
    }

    public static MovementFormModel FromMovement(MovementGetDTO movement)
    {
        var model = new MovementFormModel
        {
            Id = movement.Id,
            RequiresDescription = DescriptionMapper.HasDescription(movement.Description),
            Muscles = [
                ..MapMuscles(movement.PrimaryMuscles, MuscleRole.Primary),
                ..MapMuscles(movement.SecondaryMuscles, MuscleRole.Secondary),
                ..MapMuscles(movement.StabilizerMuscles, MuscleRole.Stabilizer)],
            DefaultPositions = (movement.DefaultExecutionPositions ?? []).ToDictionary(entry => entry.Intent, entry => entry.PositionId)
        };
        MapFields(movement, model);
        return model;
    }

    public static MovementPutDTO ToUpdateDto(MovementFormModel model)
    {
        var dto = MapUpdate(model);
        if (model.Technique is null)
            dto.ClearTechnique();
        if (model.PrimaryPattern is null)
            dto.ClearPrimaryPattern();
        return dto;
    }

    [MapperIgnoreSource(nameof(MovementPositionFormModel.Key))]
    [MapProperty(nameof(MovementPositionFormModel.Name), nameof(MovementExecutionPositionWriteDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    public static partial MovementExecutionPositionWriteDTO ToPositionDto(MovementPositionFormModel model);

    public static MovementPositionFormModel FromPosition(MovementExecutionPositionGetDTO position) => new()
    {
        Key = position.Id,
        Name = position.Name,
        PositionType = position.PositionType,
        SupportsPause = position.SupportsPause,
        SupportsIsometricHold = position.SupportsIsometricHold
    };

    private static partial void CopyFields(MovementGetDTO source, MovementGetDTO target);

    [MapperIgnoreSource(nameof(MovementGetDTO.Id))]
    [MapperIgnoreSource(nameof(MovementGetDTO.PrimaryMuscles))]
    [MapperIgnoreSource(nameof(MovementGetDTO.SecondaryMuscles))]
    [MapperIgnoreSource(nameof(MovementGetDTO.StabilizerMuscles))]
    [MapperIgnoreSource(nameof(MovementGetDTO.Variants))]
    [MapperIgnoreSource(nameof(MovementGetDTO.DefaultPausePositionId))]
    [MapperIgnoreSource(nameof(MovementGetDTO.DefaultExecutionPositions))]
    [MapperIgnoreSource(nameof(MovementGetDTO.SupportsPause))]
    [MapperIgnoreSource(nameof(MovementGetDTO.SupportsIsometricHold))]
    [MapperIgnoreTarget(nameof(MovementFormModel.Id))]
    [MapperIgnoreTarget(nameof(MovementFormModel.RequiresDescription))]
    [MapperIgnoreTarget(nameof(MovementFormModel.Muscles))]
    [MapperIgnoreTarget(nameof(MovementFormModel.DefaultPositions))]
    [MapProperty(nameof(MovementGetDTO.Description), nameof(MovementFormModel.Description), Use = nameof(@DescriptionMapper.DescriptionContent))]
    [MapProperty(nameof(MovementGetDTO.Category), nameof(MovementFormModel.Category), Use = nameof(ToCategoryReference))]
    [MapProperty(nameof(MovementGetDTO.VariantOfMovement), nameof(MovementFormModel.VariantOfMovement), Use = nameof(ToMovementReference))]
    [MapProperty(nameof(MovementGetDTO.AllowedWorkTargetTypes), nameof(MovementFormModel.AllowedWorkTargetTypes), Use = nameof(CopyWorkTargets))]
    [MapProperty(nameof(MovementGetDTO.AllowedLoadTargetTypes), nameof(MovementFormModel.AllowedLoadTargetTypes), Use = nameof(CopyLoadTargets))]
    [MapProperty(nameof(MovementGetDTO.Patterns), nameof(MovementFormModel.Patterns), Use = nameof(CopyPatterns))]
    [MapProperty(nameof(MovementGetDTO.Aliases), nameof(MovementFormModel.Aliases), Use = nameof(CopyAliases))]
    [MapProperty(nameof(MovementGetDTO.EquipmentRequirements), nameof(MovementFormModel.EquipmentRequirements), Use = nameof(ToFormEquipment))]
    [MapProperty(nameof(MovementGetDTO.ExecutionPositions), nameof(MovementFormModel.ExecutionPositions), Use = nameof(ToFormPositions))]
    private static partial void MapFields(MovementGetDTO movement, MovementFormModel model);

    [MapperIgnoreSource(nameof(MovementFormModel.Id))]
    [MapperIgnoreSource(nameof(MovementFormModel.RequiresDescription))]
    [MapperIgnoreSource(nameof(MovementFormModel.DefaultPositions))]
    [MapperIgnoreTarget(nameof(MovementPostDTO.DefaultPausePositionName))]
    [MapProperty(nameof(MovementFormModel.Name), nameof(MovementPostDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(MovementFormModel.Description), nameof(MovementPostDTO.Descriptor), Use = nameof(@DescriptionMapper.CreateDescription))]
    [MapProperty(nameof(MovementFormModel.Category), nameof(MovementPostDTO.MovementCategoryId), Use = nameof(RequireCategoryId))]
    [MapProperty(nameof(MovementFormModel.VariantOfMovement), nameof(MovementPostDTO.VariantOfMovementId), Use = nameof(ToOptionalId))]
    [MapProperty(nameof(MovementFormModel.EquipmentRequirements), nameof(MovementPostDTO.EquipmentRequirements), Use = nameof(ToCreateEquipment))]
    [MapProperty(nameof(MovementFormModel.Muscles), nameof(MovementPostDTO.Muscles), Use = nameof(ToCreateMuscles))]
    [MapProperty(nameof(MovementFormModel.ExecutionPositions), nameof(MovementPostDTO.ExecutionPositions), Use = nameof(ToPositions))]
    [MapPropertyFromSource(nameof(MovementPostDTO.DefaultExecutionPositions), Use = nameof(ToDefaults))]
    public static partial MovementPostDTO ToCreateDto(MovementFormModel model);

    [MapperIgnoreSource(nameof(MovementFormModel.Id))]
    [MapperIgnoreSource(nameof(MovementFormModel.RequiresDescription))]
    [MapperIgnoreSource(nameof(MovementFormModel.Visibility))]
    [MapperIgnoreSource(nameof(MovementFormModel.ExecutionPositions))]
    [MapperIgnoreSource(nameof(MovementFormModel.DefaultPositions))]
    [MapProperty(nameof(MovementFormModel.Name), nameof(MovementPutDTO.Name), Use = nameof(@StringNormalization.NormalizeName))]
    [MapProperty(nameof(MovementFormModel.Description), nameof(MovementPutDTO.Description), Use = nameof(@DescriptionMapper.UpdateDescription))]
    [MapProperty(nameof(MovementFormModel.Category), nameof(MovementPutDTO.MovementCategoryId), Use = nameof(RequireCategoryId))]
    [MapProperty(nameof(MovementFormModel.VariantOfMovement), nameof(MovementPutDTO.VariantOfMovementId), Use = nameof(ToOptionalId))]
    [MapProperty(nameof(MovementFormModel.EquipmentRequirements), nameof(MovementPutDTO.EquipmentRequirements), Use = nameof(ToUpdateEquipment))]
    [MapProperty(nameof(MovementFormModel.Muscles), nameof(MovementPutDTO.Muscles), Use = nameof(ToUpdateMuscles))]
    private static partial MovementPutDTO MapUpdate(MovementFormModel model);

    private static Guid RequireCategoryId(MovementReference? category) =>
        category?.Id ?? throw new InvalidOperationException("Movement category is required.");

    private static Guid? ToOptionalId(MovementReference? reference) => reference?.Id;
    private static MovementReference? ToCategoryReference(MovementCategorySummaryDTO? category) =>
        category is null ? null : new(category.Id, category.Name);
    private static MovementReference? ToMovementReference(MovementSummaryDTO? movement) =>
        movement is null ? null : new(movement.Id, movement.Name);

    private static List<WorkTargetType> CopyWorkTargets(ICollection<WorkTargetType>? values) => [..values ?? []];
    private static List<LoadTargetType> CopyLoadTargets(ICollection<LoadTargetType>? values) => [..values ?? []];
    private static List<MovementPattern> CopyPatterns(ICollection<MovementPattern>? values) => [..values ?? []];
    private static List<string> CopyAliases(ICollection<string>? values) => [..values ?? []];

    private static IEnumerable<MovementMuscleFormModel> MapMuscles(ICollection<MuscleSummaryDTO>? muscles, MuscleRole role) =>
        (muscles ?? []).Select(muscle => new MovementMuscleFormModel(muscle.Id, muscle.Name, role));

    private static List<MovementEquipmentFormModel> ToFormEquipment(ICollection<MovementEquipmentRequirementGetDTO>? values) =>
        (values ?? []).Select(requirement => new MovementEquipmentFormModel
        {
            GroupKey = requirement.GroupKey,
            Kind = requirement.Kind,
            Equipment = (requirement.Options ?? []).Select(equipment => new MovementReference(equipment.Id, equipment.Name)).ToList()
        }).ToList();

    private static ICollection<MovementEquipmentRequirementPostDTO> ToCreateEquipment(List<MovementEquipmentFormModel> requirements) =>
        requirements.Select(requirement => new MovementEquipmentRequirementPostDTO
        {
            GroupKey = StringNormalization.NormalizeName(requirement.GroupKey),
            Kind = requirement.Kind,
            EquipmentIds = requirement.Equipment.Select(equipment => equipment.Id).ToArray()
        }).ToList();

    private static ICollection<MovementEquipmentRequirementPutDTO> ToUpdateEquipment(List<MovementEquipmentFormModel> requirements) =>
        requirements.Select(requirement => new MovementEquipmentRequirementPutDTO
        {
            GroupKey = StringNormalization.NormalizeName(requirement.GroupKey),
            Kind = requirement.Kind,
            EquipmentIds = requirement.Equipment.Select(equipment => equipment.Id).ToArray()
        }).ToList();

    private static ICollection<MovementMusclePostDTO> ToCreateMuscles(List<MovementMuscleFormModel> muscles) =>
        muscles.Select(muscle => new MovementMusclePostDTO { MuscleId = muscle.MuscleId, Role = muscle.Role }).ToList();

    private static ICollection<MovementMusclePutDTO> ToUpdateMuscles(List<MovementMuscleFormModel> muscles) =>
        muscles.Select(muscle => new MovementMusclePutDTO { MuscleId = muscle.MuscleId, Role = muscle.Role }).ToList();

    private static List<MovementPositionFormModel> ToFormPositions(ICollection<MovementExecutionPositionGetDTO>? positions) =>
        (positions ?? []).Select(FromPosition).ToList();

    private static ICollection<MovementExecutionPositionWriteDTO> ToPositions(List<MovementPositionFormModel> positions) =>
        positions.Select(ToPositionDto).ToList();

    private static ICollection<MovementDefaultExecutionPositionPostDTO> ToDefaults(MovementFormModel model) =>
        model.DefaultPositions.Select(entry => new MovementDefaultExecutionPositionPostDTO
        {
            Intent = entry.Key,
            PositionName = StringNormalization.NormalizeName(model.ExecutionPositions.Single(position => position.Key == entry.Value).Name)
        }).ToList();
}
