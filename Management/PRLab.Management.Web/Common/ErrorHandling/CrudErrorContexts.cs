using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Models.Navigation;

namespace PRLab.Management.Web.Common.ErrorHandling;

public sealed class CrudErrorContexts
{
    public CrudErrorContexts(EntityPageDefinition page)
    {
        ArgumentNullException.ThrowIfNull(page);

        var messages = page.Messages;

        List = new()
        {
            UnexpectedFailureMessage = page.LoadingFailedMessage
        };

        Details = List with
        {
            NotFoundMessage = messages.NotFound
        };

        Deletion = new()
        {
            NotFoundMessage = messages.NotFound,
            ConflictMessage = messages.DeleteConflict,
            UnexpectedFailureMessage = messages.DeleteFailed
        };

        Submission = new()
        {
            NotFoundMessage = messages.NotFound,
            AuthorizationFailedMessage = messages.SubmissionAuthorizationFailed,
            ConflictMessage = messages.SubmissionConflict,
            ValidationFailedMessage = ManagementLabels.Messages.ValidationFailed,
            UnexpectedFailureMessage = ManagementLabels.Messages.SubmissionFailed
        };

        Visibility = new()
        {
            NotFoundMessage = messages.NotFound,
            AuthorizationFailedMessage = messages.VisibilityAuthorizationFailed,
            ValidationFailedMessage = "The requested visibility is not permitted.",
            UnexpectedFailureMessage = messages.VisibilityFailed
        };
    }

    public ApiErrorContext List { get; }
    public ApiErrorContext Details { get; }
    public ApiErrorContext Deletion { get; }
    public ApiErrorContext Submission { get; }
    public ApiErrorContext Visibility { get; }
}
