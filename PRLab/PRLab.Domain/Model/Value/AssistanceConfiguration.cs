using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Value;

public sealed record AssistanceConfiguration
{
    public const int MaxInstructionsLength = 1000;

    public AssistanceMechanism Mechanism { get; private set; }
    public AssistanceEffect Effect { get; private set; }
    public EquipmentId? EquipmentId { get; private set; }
    public string? Instructions { get; private set; }

    private AssistanceConfiguration() { }

    [JsonConstructor]
    private AssistanceConfiguration(
        AssistanceMechanism mechanism,
        AssistanceEffect effect,
        EquipmentId? equipmentId,
        string? instructions)
    {
        if (!System.Enum.IsDefined(mechanism))
        {
            throw new ArgumentOutOfRangeException(nameof(mechanism));
        }

        if ((effect & ~(AssistanceEffect.Stability | AssistanceEffect.ForceReduction)) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(effect));
        }

        if (equipmentId is { } id)
        {
            DomainGuard.NotEmptyId(id.Value, nameof(equipmentId));
        }

        if (mechanism == AssistanceMechanism.Equipment && equipmentId is null ||
            mechanism == AssistanceMechanism.Partner && equipmentId is not null)
        {
            throw new ArgumentException("Equipment assistance requires an equipment reference, and partner assistance cannot carry one.", nameof(equipmentId));
        }

        var instructionText = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim();
        if (instructionText?.Length > MaxInstructionsLength)
        {
            throw new ArgumentOutOfRangeException(nameof(instructions));
        }

        Mechanism = mechanism;
        Effect = effect;
        EquipmentId = equipmentId;
        Instructions = instructionText;
    }

    public static AssistanceConfiguration New(
        AssistanceMechanism mechanism,
        AssistanceEffect effect = AssistanceEffect.None,
        EquipmentId? equipmentId = null,
        string? instructions = null) =>
        new(mechanism, effect, equipmentId, instructions);

    internal static AssistanceConfiguration[] CopyConfigurations(IEnumerable<AssistanceConfiguration> configurations)
    {
        ArgumentNullException.ThrowIfNull(configurations);

        var copies = new HashSet<AssistanceConfiguration>();
        foreach (var configuration in configurations)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            if (!copies.Add(configuration with { }))
            {
                throw new ArgumentException("Duplicate assistance configuration.", nameof(configurations));
            }
        }

        return Order(copies).ToArray();
    }

    internal static IOrderedEnumerable<AssistanceConfiguration> Order(IEnumerable<AssistanceConfiguration> configurations) =>
        configurations
            .OrderBy(configuration => configuration.Mechanism)
            .ThenBy(configuration => configuration.EquipmentId?.Value)
            .ThenBy(configuration => configuration.Effect)
            .ThenBy(configuration => configuration.Instructions, StringComparer.Ordinal);
}
