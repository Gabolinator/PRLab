using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;

[FeatureState]
public sealed record EquipmentState
{
    public ImmutableArray<EquipmentGetDTO> Equipments { get; init; } = [];

    public LoadingState EquipmentLoadingState { get; init; } = LoadingState.Initial();
   
}
