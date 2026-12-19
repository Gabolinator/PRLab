using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Store.Common;

public sealed record EntityVisibilityOperation(
    LoadingState LoadingState,
    VisibilityScope? ConfirmedVisibility = null,
    Guid? ListRequestId = null,
    Guid? DetailsRequestId = null,
    Guid? SubmissionRequestId = null);
