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
    public Guid? DetailsEquipmentId { get; init; }
    public EquipmentGetDTO? EquipmentDetails { get; init; }
    public LoadingState EquipmentDetailsLoadingState { get; init; } = LoadingState.Initial();
    public LoadingState EquipmentSubmissionState { get; init; } = LoadingState.Initial();
    public ImmutableDictionary<Guid, LoadingState> DeletionOperations { get; init; } = ImmutableDictionary<Guid, LoadingState>.Empty;
    public ImmutableDictionary<Guid, EquipmentVisibilityOperation> VisibilityOperations { get; init; } = ImmutableDictionary<Guid, EquipmentVisibilityOperation>.Empty;
    public ImmutableDictionary<string, ImmutableArray<string>> SubmissionValidationErrors { get; init; } = ImmutableDictionary<string, ImmutableArray<string>>.Empty;
}
