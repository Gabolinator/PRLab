using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;

public sealed record EquipmentVisibilityOperation(
    LoadingState LoadingState,
    VisibilityScope? ConfirmedVisibility = null,
    Guid? ListRequestId = null,
    Guid? DetailsRequestId = null,
    Guid? SubmissionRequestId = null);
