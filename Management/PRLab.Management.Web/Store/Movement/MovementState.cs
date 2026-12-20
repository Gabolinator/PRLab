using Fluxor;
using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Movement;

[FeatureState]
public sealed record MovementState : VisibilityEntityState<MovementGetDTO>
{
    public ImmutableDictionary<Guid, LoadingState> PositionOperations { get; init; } = ImmutableDictionary<Guid, LoadingState>.Empty;
}
