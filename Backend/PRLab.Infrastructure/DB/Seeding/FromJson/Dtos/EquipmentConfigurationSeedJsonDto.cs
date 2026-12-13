using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos;

public sealed record EquipmentConfigurationSeedJsonDto
{
    public Guid EquipmentId { get; init; }
    public string? EquipmentNameKey { get; init; }
    public int? Quantity { get; init; }
    public EquipmentMeasurementSeedJsonDto? Measurement { get; init; }
    public EquipmentUsage? Usage { get; init; }
    public bool IsQuantityFixed { get; init; }
    public int? ExerciseStepSequence { get; init; }

    public static EquipmentConfigurationSeedJsonDto FromConfiguration(
        EquipmentConfiguration configuration,
        EquipmentSeedCatalog? catalog = null) =>
        new()
        {
            EquipmentId = configuration.EquipmentId.Value,
            EquipmentNameKey = catalog?.GetRequiredById(configuration.EquipmentId).NameKey,
            Quantity = configuration.Quantity,
            Measurement = configuration.Measurement is { } measurement
                ? new EquipmentMeasurementSeedJsonDto(measurement.Type, measurement.Value, measurement.Unit)
                : null,
            Usage = configuration.Usage,
            IsQuantityFixed = configuration.IsQuantityFixed
        };

    public EquipmentConfiguration ToDomain(EquipmentSeedCatalog? equipment, bool ignoreReferenceIds = false)
    {
        var catalog = equipment ?? throw new InvalidOperationException("Equipment configuration seeds require a shared equipment catalog.");
        var referencedEquipment = (ignoreReferenceIds || EquipmentId == Guid.Empty) && EquipmentNameKey is { Length: > 0 } name
            ? catalog.GetRequiredByNameKey(name)
            : EquipmentId != Guid.Empty
                ? catalog.GetRequiredById(new EquipmentId(EquipmentId))
                : throw new ArgumentException("An equipment seed configuration requires a valid equipment reference.");
        var configuration = EquipmentConfiguration.New(referencedEquipment.Id, Quantity,
            Measurement is { } measurement ? EquipmentMeasurement.New(measurement.Type, measurement.Value, measurement.Unit) : null,
            Usage, IsQuantityFixed);
        configuration.ValidateFor(referencedEquipment);
        return configuration;
    }
}

public sealed record EquipmentMeasurementSeedJsonDto(EquipmentConfigurationType Type, decimal Value, EquipmentMeasurementUnit Unit);
