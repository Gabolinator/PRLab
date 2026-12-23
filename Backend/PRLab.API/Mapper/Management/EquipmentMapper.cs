using PRLab.API.Mapper.Shared;
using Riok.Mapperly.Abstractions;
using PRLab.API.DTO.Management.Description;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.API.DTO.Management.Equipment;
using PRLab.Application.Features.Equipment;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Utilities;

namespace PRLab.API.Mapper.Management;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target, AutoUserMappings = false)]
[UseStaticMapper(typeof(IdentifierMapper))]
public static partial class EquipmentMapper
{
    public static EquipmentGetDTO ToGetDTO(Equipment equipment)
    {
        return ToGetDTO(
            equipment,
            (LocalizationHelper.Language?)null
        );
    }

    public static EquipmentGetDTO ToGetDTO(
        Equipment equipment,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(equipment);

        var aliases =
            equipment.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray();

        return MapResponse(
            equipment,
            DescriptionMapper.ToGetDTO(equipment.Description, language),
            aliases,
            equipment.SupportedConfigurationTypes.ToArray());
    }

    public static IReadOnlyCollection<EquipmentGetDTO> ToGetDTOs(
        IReadOnlyCollection<Equipment> equipments)
    {
        return ToGetDTOs(
            equipments,
            (LocalizationHelper.Language?)null
        );
    }

    public static IReadOnlyCollection<EquipmentGetDTO> ToGetDTOs(
        IReadOnlyCollection<Equipment> equipments,
        LocalizationHelper.Language? language)
    {
        ArgumentNullException.ThrowIfNull(equipments);

        return equipments
            .Select(equipment => ToGetDTO(equipment, language))
            .ToList();
    }

    [MapProperty(nameof(EquipmentPostDTO.Descriptor) + "." + nameof(DescriptionPostDTO.Content), nameof(CreateEquipmentCommand.DescriptionContent))]
    [MapProperty(nameof(EquipmentPostDTO.Descriptor) + "." + nameof(DescriptionPostDTO.Language), nameof(CreateEquipmentCommand.DescriptionLanguage))]
    public static partial CreateEquipmentCommand ToCreateCommand(EquipmentPostDTO payload);

    [MapProperty(nameof(Equipment.Visibility) + "." + nameof(VisibilityInfo.Scope), nameof(EquipmentGetDTO.Visibility))]
    private static partial EquipmentGetDTO MapResponse(
        Equipment equipment,
        DescriptionGetDTO descriptor,
        IReadOnlyList<string> aliases,
        IReadOnlyList<EquipmentConfigurationType> supportedConfigurationTypes);
}
