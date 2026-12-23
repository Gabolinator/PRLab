using PRLab.API.DTO.Management.Description;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Equipment;

namespace PRLab.API.DTO.Management.Equipment;

public record EquipmentGetDTO(
    Guid Id,
    string Name,
    DescriptionGetDTO Descriptor,
    VisibilityScope Visibility)
{
    public IReadOnlyList<string> Aliases { get; init; } = [];
    public IReadOnlyList<EquipmentConfigurationType> SupportedConfigurationTypes { get; init; } = [];
}


