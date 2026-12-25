namespace PRLab.Management.Web.Common.Localization;

public sealed record EntityMessages
{
    public EntityMessages(string entityName)
    {
        NotFound = $"{entityName} was not found.";

        Deleted = $"{entityName} deleted.";
        DeleteFailed = $"Unable to delete {entityName}. Try again.";
        DeleteConflict = $"{entityName} is referenced by other entities and cannot be deleted.";

        SubmissionConflict = $"{entityName} with this name already exists.";
        SubmissionAuthorizationFailed = $"You are not authorized to save {entityName}.";

        VisibilityUpdated = $"{entityName} visibility updated.";
        VisibilityFailed = $"Unable to change {entityName} visibility. Try again.";
        VisibilityAuthorizationFailed = $"You are not authorized to change this {entityName}'s visibility.";

        ConfirmDelete = $"Delete {entityName} '{{0}}'?";
    }

    public string NotFound { get; init; }

    public string Deleted { get; init; }
    public string DeleteFailed { get; init; }
    public string DeleteConflict { get; init; }

    public string SubmissionConflict { get; init; }
    public string SubmissionAuthorizationFailed { get; init; }

    public string VisibilityUpdated { get; init; }
    public string VisibilityFailed { get; init; }
    public string VisibilityAuthorizationFailed { get; init; }

    public string ConfirmDelete { get; init; }

    public string GetConfirmDeleteMessage(string name) =>
        string.Format(ConfirmDelete, name);
}