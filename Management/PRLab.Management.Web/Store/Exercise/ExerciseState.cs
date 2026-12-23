using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Exercise;

[FeatureState]
public sealed record ExerciseState : VisibilityEntityState<ExerciseGetDTO>
{
}
