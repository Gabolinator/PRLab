using System.Text.Json.Serialization;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value;

public sealed record EquipmentConfiguration
{
    public EquipmentId EquipmentId { get; private set; }
    public int? Quantity { get; private set; }
    public EquipmentMeasurement? Measurement { get; private set; }
    public EquipmentUsage? Usage { get; private set; }
    public bool IsQuantityFixed { get; private set; }

    private EquipmentConfiguration() { }

    [JsonConstructor]
    private EquipmentConfiguration(
        EquipmentId equipmentId,
        int? quantity,
        EquipmentMeasurement? measurement,
        EquipmentUsage? usage,
        bool isQuantityFixed = false)
    {
        DomainGuard.NotEmptyId(equipmentId.Value, nameof(equipmentId));
        if (quantity is <= 0 || isQuantityFixed && quantity is null)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity));
        }

        if (usage is { } specifiedUsage && !System.Enum.IsDefined(specifiedUsage))
        {
            throw new ArgumentOutOfRangeException(nameof(usage));
        }

        EquipmentId = equipmentId;
        Quantity = quantity;
        Measurement = measurement;
        Usage = usage;
        IsQuantityFixed = isQuantityFixed;
    }

    public static EquipmentConfiguration New(
        EquipmentId equipmentId,
        int? quantity = null,
        EquipmentMeasurement? measurement = null,
        EquipmentUsage? usage = null,
        bool isQuantityFixed = false) =>
        new(equipmentId, quantity, measurement, usage, isQuantityFixed);

    public void ValidateFor(Equipment equipment)
    {
        ArgumentNullException.ThrowIfNull(equipment);
        if (equipment.Id != EquipmentId)
        {
            throw new ArgumentException("The configuration refers to a different equipment item.", nameof(equipment));
        }

        if (Measurement is { } measurement && !equipment.SupportedConfigurationTypes.Contains(measurement.Type))
        {
            throw new ArgumentException($"'{equipment.Name}' does not support '{measurement.Type}' measurements.", nameof(equipment));
        }
    }

    public EquipmentConfiguration Apply(EquipmentConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (configuration.EquipmentId != EquipmentId)
        {
            throw new ArgumentException("An override must refer to the same equipment.", nameof(configuration));
        }

        if (IsQuantityFixed && configuration.Quantity is { } quantity && quantity != Quantity)
        {
            throw new ArgumentException($"The exercise requires quantity {Quantity} for equipment '{EquipmentId}'.");
        }

        if (Measurement is { } inherited && configuration.Measurement is { } supplied && inherited.Type != supplied.Type)
        {
            throw new ArgumentException("An override cannot replace a measurement with a different measurement type.");
        }

        return New(
            EquipmentId,
            configuration.Quantity ?? Quantity,
            configuration.Measurement ?? Measurement,
            configuration.Usage ?? Usage,
            IsQuantityFixed);
    }
}
