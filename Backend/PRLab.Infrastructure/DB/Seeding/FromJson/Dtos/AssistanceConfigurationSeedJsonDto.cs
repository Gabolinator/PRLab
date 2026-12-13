using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Infrastructure.DB.Seeding.FromJson.Dtos;

public sealed record AssistanceConfigurationSeedJsonDto(
    AssistanceMechanism Mechanism,
    AssistanceEffect Effect = AssistanceEffect.None,
    Guid? EquipmentId = null,
    string? Instructions = null,
    string? EquipmentNameKey = null)
{
    public static AssistanceConfigurationSeedJsonDto FromDomain(AssistanceConfiguration configuration, EquipmentSeedCatalog? equipment) =>
        new(configuration.Mechanism, configuration.Effect, configuration.EquipmentId?.Value, configuration.Instructions,
            configuration.EquipmentId is { } id ? equipment?.GetRequiredById(id).NameKey : null);

    public AssistanceConfiguration ToDomain(EquipmentSeedCatalog? equipment = null, bool ignoreReferenceIds = false)
    {
        EquipmentId? resolvedId = EquipmentId is { } id ? new EquipmentId(id) : null;
        if (resolvedId.HasValue && equipment is not null)
        {
            resolvedId = ignoreReferenceIds && EquipmentNameKey is { Length: > 0 } name
                ? equipment.GetRequiredByNameKey(name).Id
                : equipment.GetRequiredById(resolvedId.Value).Id;
        }

        if (resolvedId is null && EquipmentNameKey is not null)
        {
            throw new ArgumentException("An assistance equipment seed reference requires an equipment identifier.");
        }

        return AssistanceConfiguration.New(Mechanism, Effect, resolvedId, Instructions);
    }
}
