using PRLab.API.Mapper.Shared;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;

namespace PRLab.API.DTO.Shared.Exercise.Relation;

public sealed record EquipmentConfigurationDTO(
    Guid EquipmentId,
    int? Quantity = null,
    EquipmentMeasurementDTO? Measurement = null,
    EquipmentUsage? Usage = null,
    bool IsQuantityFixed = false)
{
    public static EquipmentConfigurationDTO FromDomain(EquipmentConfiguration configuration) =>
        EquipmentConfigurationMapper.ToGetDTO(configuration);

    public EquipmentConfiguration ToDomain() =>
        EquipmentConfiguration.New(IdentifierMapper.ToEquipmentId(EquipmentId), Quantity,
            Measurement is { } measurement ? EquipmentMeasurement.New(measurement.Type, measurement.Value, measurement.Unit) : null,
            Usage, IsQuantityFixed);
}

public sealed record EquipmentMeasurementDTO(EquipmentConfigurationType Type, decimal Value, EquipmentMeasurementUnit Unit);
