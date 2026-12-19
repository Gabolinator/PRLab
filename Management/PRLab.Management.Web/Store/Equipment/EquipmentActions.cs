using System.Collections.Immutable;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Store.Equipment;

public sealed record LoadEquipmentAction
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadEquipmentSuccessAction(Guid RequestId, ImmutableArray<EquipmentGetDTO> Equipments);

public sealed record LoadEquipmentFailureAction(Guid RequestId, string ErrorMessage);
