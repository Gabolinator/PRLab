using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.MovementCategory;

[FeatureState]
public sealed record MovementCategoryState : VisibilityEntityState<MovementCategoryGetDTO>
{
}
