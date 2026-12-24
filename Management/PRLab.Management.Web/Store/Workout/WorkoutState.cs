using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Workout;

[FeatureState]
public sealed record WorkoutState : VisibilityEntityState<WorkoutGetDTO>
{
}
