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
        public const string Cancel = "Cancel";
        public const string Close = "Close";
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
    }
}
