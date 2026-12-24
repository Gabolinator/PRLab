using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Equipment;
using Riok.Mapperly.Abstractions;

namespace PRLab.Management.Web.Mappers;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Both, AutoUserMappings = false)]
public static partial class EquipmentFormMapper
{
    public static EquipmentFormModel FromEquipment(EquipmentGetDTO equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        var model = EquipmentFormModel.CreateForEdit(equipment.Aliases ?? [], DescriptionMapper.HasDescription(equipment.Descriptor));
        MapEquipmentFields(equipment, model);
        return model;
    }

    [MapperIgnoreSource(nameof(EquipmentFormModel.Mode))]
    [MapperIgnoreSource(nameof(EquipmentFormModel.RequiresDescription))]
    [MapProperty(nameof(EquipmentFormModel.Aliases), nameof(EquipmentPostDTO.Aliases), Use = nameof(CopyAliases))]
    [MapProperty(nameof(EquipmentFormModel.Name), nameof(EquipmentPostDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(EquipmentFormModel.Visibility), nameof(EquipmentPostDTO.VisibilityScope))]
    [MapProperty(nameof(EquipmentFormModel.Description), nameof(EquipmentPostDTO.Descriptor), Use = nameof(@DescriptionMapper.CreateDescription))]
    public static partial EquipmentPostDTO ToCreateDto(EquipmentFormModel model);
    
    [MapperIgnoreSource(nameof(EquipmentFormModel.Mode))]
    [MapperIgnoreSource(nameof(EquipmentFormModel.RequiresDescription))]
    [MapperIgnoreSource(nameof(EquipmentFormModel.Visibility))]
    [MapProperty(nameof(EquipmentFormModel.Aliases), nameof(EquipmentPutDTO.Aliases), Use = nameof(CopyAliases))]
    [MapProperty(nameof(EquipmentFormModel.Name), nameof(EquipmentPutDTO.Name), Use = nameof(NormalizeName))]
    [MapProperty(nameof(EquipmentFormModel.Description), nameof(EquipmentPutDTO.Description), Use = nameof(@DescriptionMapper.UpdateDescription))]
    public static partial EquipmentPutDTO ToUpdateDto(EquipmentFormModel model);

    [MapperIgnoreSource(nameof(EquipmentGetDTO.Id))]
    [MapperIgnoreSource(nameof(EquipmentGetDTO.Aliases))]
    [MapperIgnoreSource(nameof(EquipmentGetDTO.SupportedConfigurationTypes))]
    [MapperIgnoreTarget(nameof(EquipmentFormModel.Mode))]
    [MapperIgnoreTarget(nameof(EquipmentFormModel.RequiresDescription))]
    [MapperIgnoreTarget(nameof(EquipmentFormModel.Aliases))]
    [MapProperty(nameof(EquipmentGetDTO.Descriptor), nameof(EquipmentFormModel.Description), Use = nameof(@DescriptionMapper.DescriptionContent))]
    private static partial void MapEquipmentFields(EquipmentGetDTO equipment, EquipmentFormModel model);

    private static ICollection<string> CopyAliases(List<string> aliases) => [..aliases];
    
    private static string NormalizeName(string name) => PRLab.Common.Formatting.StringNormalization.NormalizeName(name);

}
