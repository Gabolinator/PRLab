using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Muscle;

[FeatureState]
public sealed record MuscleState : EntityState<MuscleGetDTO>
{
}

