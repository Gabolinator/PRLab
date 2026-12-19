using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Equipment;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class EquipmentFormMapper
{
    public static EquipmentFormModel FromEquipment(EquipmentGetDTO equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        var model = EquipmentFormModel.CreateForEdit(equipment.Aliases ?? [], !string.IsNullOrWhiteSpace(equipment.Descriptor?.Content));
        MapEquipmentFields(equipment, model);
        return model;
    }

    [MapperIgnoreSource(nameof(EquipmentFormModel.Mode))]
    [MapperIgnoreSource(nameof(EquipmentFormModel.RequiresDescription))]
    [MapProperty(nameof(EquipmentFormModel.Aliases), nameof(EquipmentPostDTO.Aliases), Use = nameof(CopyAliases))]
    [MapProperty(nameof(EquipmentFormModel.Name), nameof(EquipmentPostDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(EquipmentFormModel.Visibility), nameof(EquipmentPostDTO.VisibilityScope))]
    [MapProperty(nameof(EquipmentFormModel.Description), nameof(EquipmentPostDTO.Descriptor), Use = nameof(MapCreateDescription))]
    public static partial EquipmentPostDTO ToCreateDto(EquipmentFormModel model);

    [MapperIgnoreSource(nameof(EquipmentFormModel.Mode))]
    [MapperIgnoreSource(nameof(EquipmentFormModel.RequiresDescription))]
    [MapperIgnoreSource(nameof(EquipmentFormModel.Visibility))]
    [MapProperty(nameof(EquipmentFormModel.Aliases), nameof(EquipmentPutDTO.Aliases), Use = nameof(CopyAliases))]
    [MapProperty(nameof(EquipmentFormModel.Name), nameof(EquipmentPutDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(EquipmentFormModel.Description), nameof(EquipmentPutDTO.Description), Use = nameof(MapUpdateDescription))]
    public static partial EquipmentPutDTO ToUpdateDto(EquipmentFormModel model);

    [MapperIgnoreSource(nameof(EquipmentGetDTO.Id))]
    [MapperIgnoreSource(nameof(EquipmentGetDTO.Aliases))]
    [MapperIgnoreTarget(nameof(EquipmentFormModel.Mode))]
    [MapperIgnoreTarget(nameof(EquipmentFormModel.RequiresDescription))]
    [MapperIgnoreTarget(nameof(EquipmentFormModel.Aliases))]
    [MapProperty(nameof(EquipmentGetDTO.Descriptor), nameof(EquipmentFormModel.Description), Use = nameof(MapDescriptionContent))]
    private static partial void MapEquipmentFields(EquipmentGetDTO equipment, EquipmentFormModel model);

    private static string NormalizeName(string name) => name.Trim();

    private static string? MapDescriptionContent(DescriptionGetDTO? description) => description?.Content;

    private static DescriptionPostDTO? MapCreateDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : new DescriptionPostDTO { Content = description.Trim() };

    private static DescriptionPutDTO? MapUpdateDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : new DescriptionPutDTO { Content = description.Trim() };

    private static ICollection<string> CopyAliases(List<string> aliases) => [..aliases];
}
