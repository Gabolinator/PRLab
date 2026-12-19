using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.MovementCategory;

public sealed record MovementCategoryVisibilityOperation(
    LoadingState LoadingState,
    VisibilityScope? ConfirmedVisibility = null,
    Guid? ListRequestId = null,
    Guid? DetailsRequestId = null,
    Guid? SubmissionRequestId = null);