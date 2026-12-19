using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Equipment;

internal static class EquipmentErrorContexts
{
    public static readonly ApiErrorContext Deletion = new()
    {
        NotFoundMessage = "Equipment was not found.",
        ConflictMessage = ManagementLabels.Messages.EquipmentDeleteConflict,
        UnexpectedFailureMessage = ManagementLabels.Messages.EquipmentDeleteFailed
    };
    public static readonly ApiErrorContext List = new()
    {
        UnexpectedFailureMessage = ManagementPages.Equipment.LoadingFailedMessage
    };

    public static readonly ApiErrorContext Details = List with
    {
        NotFoundMessage = "Equipment was not found."
    };

    public static readonly ApiErrorContext Submission = new()
    {
        NotFoundMessage = Details.NotFoundMessage,
        AuthorizationFailedMessage = "You are not authorized to save equipment.",
        // Equipment POST and PUT currently return 409 specifically for a duplicate name.
        ConflictMessage = "An equipment with this name already exists.",
        ValidationFailedMessage = ManagementLabels.Messages.ValidationFailed,
        UnexpectedFailureMessage = ManagementLabels.Messages.SubmissionFailed
    };

    public static readonly ApiErrorContext Visibility = new()
    {
        NotFoundMessage = Details.NotFoundMessage,
        AuthorizationFailedMessage = "You are not authorized to change this equipment's visibility.",
        ValidationFailedMessage = "The requested visibility is not permitted.",
        UnexpectedFailureMessage = "Unable to change equipment visibility. Try again."
    };
}
