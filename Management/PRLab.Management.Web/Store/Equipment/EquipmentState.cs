using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;

[FeatureState]
public sealed record EquipmentState : VisibilityEntityState<EquipmentGetDTO>
{
}
