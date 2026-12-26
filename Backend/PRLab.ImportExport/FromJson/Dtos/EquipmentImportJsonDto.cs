using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson.Dtos;

public sealed record EquipmentImportJsonDto : EntityImportData
{

    public IReadOnlyList<string> Aliases { get; init; } = [];

    public IReadOnlyList<EquipmentConfigurationType> SupportedConfigurationTypes { get; init; } = [];

    public DescriptionImportJsonDto? Description { get; init; }

    public static EquipmentImportJsonDto FromEquipment(Equipment equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);

        return new EquipmentImportJsonDto
        {
            Id = equipment.Id.Value,
            Name = equipment.Name,
            Aliases = equipment.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray(),
            NameKey = equipment.NameKey,
            SupportedConfigurationTypes = equipment.SupportedConfigurationTypes.ToArray(),
            Description = equipment.Description is null
                ? null
                : DescriptionImportJsonDto.FromDescription(equipment.Description),
            Origin = equipment.Ownership.Origin,
            OwnerUserId = equipment.Ownership.OwnerUserId?.Value,
            VisibilityScope = equipment.Visibility.Scope,
            Action = ImportOperation.Ignore,
        };
    }
}
