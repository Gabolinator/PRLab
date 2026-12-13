using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Equipment;

namespace PRLab.Domain.Model.Value;

public sealed record EquipmentMeasurement
{
    public EquipmentConfigurationType Type { get; private set; }
    public decimal Value { get; private set; }
    public EquipmentMeasurementUnit Unit { get; private set; }

    private EquipmentMeasurement() { }

    [JsonConstructor]
    private EquipmentMeasurement(EquipmentConfigurationType type, decimal value, EquipmentMeasurementUnit unit)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        var compatible = type switch
        {
            EquipmentConfigurationType.Height or EquipmentConfigurationType.Length =>
                unit is EquipmentMeasurementUnit.Centimeters or EquipmentMeasurementUnit.Inches,
            EquipmentConfigurationType.Angle => unit == EquipmentMeasurementUnit.Degrees,
            EquipmentConfigurationType.Resistance => unit is EquipmentMeasurementUnit.Kilograms or EquipmentMeasurementUnit.Pounds,
            _ => false
        };
        if (!compatible)
        {
            throw new ArgumentException($"Measurement unit '{unit}' is incompatible with '{type}'.", nameof(unit));
        }

        Type = type;
        Value = value;
        Unit = unit;
    }

    public static EquipmentMeasurement New(EquipmentConfigurationType type, decimal value, EquipmentMeasurementUnit unit) =>
        new(type, value, unit);
}
