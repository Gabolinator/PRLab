namespace PRLab.Management.Web.Common.Localization;

public static class ManagementLabels
{
    public const string ApplicationName = "PRLab Management";

    public static class Columns
    {
        public const string Id = "ID";
        public const string Name = "Name";
        public const string Description = "Description";
        public const string Visibility = "Visibility";
        public const string Aliases = "Aliases";
        public const string Alias = "Alias";
        public const string Actions = "Actions";
        public const string CreatedAt = "Created at";
        public const string UpdatedAt = "Updated at";
    }

    public static class Actions
    {
        public const string Create = "Create";
        public const string Edit = "Edit";
        public const string Delete = "Delete";
        public const string View = "View";
        public const string Refresh = "Refresh";
        public const string Export = "Export";
        public const string SelectAllMatchingRows = "Select all matching rows";
        public const string SelectCurrentPage = "Select current page";
        public const string SelectRow = "Select row";
        public const string Save = "Save";
        public const string SaveChanges = "Save changes";
        public const string Reset = "Reset";
        public const string Discard = "Discard";
        public const string Cancel = "Cancel";
        public const string Close = "Close";
        public const string Add = "Add";
        public const string ClearAll = "Clear all";
        public const string Back = "Back";
        public const string ToggleNavigation = "Toggle navigation";
    }

    public static class Messages
    {
        public const string SearchPlaceholder = "Search...";
        public const string Loading = "Loading data…";
        public const string Empty = "No items found.";
        public const string NoMatchingResults = "No items match the filters.";
        public const string LoadingFailed = "Unable to load data. Try again.";
        public const string NotImplementedTitle = "Not implemented";
        public const string NotImplementedMessage = "The {0} functionality is not implemented yet.";
        public const string UnsavedChangesTitle = "Unsaved changes";
        public const string UnsavedChanges = "Discard your unsaved changes?";
        public const string Saving = "Saving…";
        public const string ValidationFailed = "Check the form and correct the validation errors.";
        public const string InvalidRequest = "The request is invalid. Check the supplied values and try again.";
        public const string SubmissionFailed = "Unable to save changes. Try again.";
        public const string AuthenticationRequired = "Sign in to continue.";
        public const string AuthorizationFailed = "You do not have permission to perform this operation.";
        public const string ResourceNotFound = "The requested resource was not found.";
        public const string Conflict = "The request conflicts with existing data. Review your changes and try again.";
        public const string TooManyRequests = "Too many requests. Wait a moment and try again.";
        public const string OperationFailed = "Unable to complete the operation. Try again.";
        public const string EquipmentVisibilityUpdated = "Equipment visibility updated.";
        public const string ConfirmUpdateTitle = "Confirm update";
        public const string ConfirmUpdateMessage = "Save changes to {0}?";
        public const string ConfirmDeleteTitle = "Confirm deletion";
        public const string ConfirmDeleteMessage = "Delete equipment '{0}'?";
        public const string EquipmentDeleted = "Equipment deleted.";
        public const string EquipmentDeleteFailed = "Unable to delete equipment. Try again.";
        public const string EquipmentDeleteConflict = "Equipment is referenced by other entities and cannot be deleted.";
    }
}
