namespace PRLab.Management.Web.Common.Localization;

public static class ManagementLabels
{
    public const string ApplicationName = "PRLab Management";

    public static class Columns
    {
        public const string Id = "ID";
        public const string Name = "Name";
        public const string Description = "Description";
        public const string BaseCategory = "Base category";
        public const string Category = "Category";
        public const string DefaultWorkTarget = "Default work target";
        public const string AllowedWorkTargets = "Allowed work targets";
        public const string AllowedLoadTargets = "Allowed load targets";
        public const string Laterality = "Laterality";
        public const string Technique = "Technique";
        public const string PrimaryPattern = "Primary pattern";
        public const string Patterns = "Patterns";
        public const string VariantOf = "Variant of";
        public const string Variants = "Variants";
        public const string PrimaryMuscles = "Primary muscles";
        public const string SecondaryMuscles = "Secondary muscles";
        public const string StabilizerMuscles = "Stabilizer muscles";
        public const string EquipmentRequirements = "Equipment requirements";
        public const string GroupKey = "Group key";
        public const string RequirementKind = "Requirement kind";
        public const string Equipment = "Equipment";
        public const string Movement = "Movement";
        public const string Movements = "Movements";
        public const string ExerciseSteps = "Exercise steps";
        public const string Steps = "Steps";
        public const string WorkTarget = "Work target";
        public const string WorkTargetScope = "Work target scope";
        public const string LoadTarget = "Load target";
        public const string LoadReference = "Load reference";
        public const string RestBetweenReps = "Rest between repetitions";
        public const string TransitionAfterStep = "Transition after step";
        public const string ExecutionInstructions = "Execution instructions";
        public const string PositionInstructions = "Position instructions";
        public const string EquipmentConfigurations = "Equipment configurations";
        public const string AssistanceConfigurations = "Assistance configurations";
        public const string ExecutionPositions = "Execution positions";
        public const string PositionType = "Position type";
        public const string SupportsPause = "Supports pause";
        public const string SupportsIsometricHold = "Supports isometric hold";
        public const string DefaultExecutionPositions = "Default execution positions";
        public const string Position = "Position";
        public const string Intent = "Intent";
        public const string Pause = "Pause";
        public const string IsometricHold = "Isometric hold";
        public const string LatinName = "Latin name";
        public const string BodySection = "Body section";
        public const string Functions = "Functions";
        public const string Function = "Function";
        public const string Role = "Role";
        public const string Antagonists = "Antagonists";
        public const string None = "None";
        public const string Yes = "Yes";
        public const string No = "No";
        public const string Visibility = "Visibility";
        public const string Aliases = "Aliases";
        public const string Alias = "Alias";
        public const string Actions = "Actions";
        public const string CreatedAt = "Created at";
        public const string UpdatedAt = "Updated at";
    }

    public static class Actions
    {
        public const string ExpandAll = "Expand All";
        public const string CollapseAll = "Collapse All";
        public const string Create = "Create";
        public const string Edit = "Edit";
        public const string Delete = "Delete";
        public const string View = "View";
        public const string Refresh = "Refresh";
        public const string Export = "Export";
        public const string Import = "Import";
        public const string Columns = "Columns";
        public const string RestoreDefaults = "Restore defaults";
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

    public static class Import
    {
        public const string EntityType = "Entity type";
        public const string ChooseFile = "Choose seed JSON file";
        public const string ReplaceFile = "Replace seed JSON file";
        public const string RemoveFile = "Remove file";
        public const string FileLimit = "JSON files up to 5 MB.";
        public const string FileError = "Unable to read the selected JSON file.";
        public const string Mode = "Execution options";
        public const string Respect = "Respect seed actions";
        public const string Force = "Force create or update";
        public const string FullReseed = "Full reseed";
        public const string RespectDescription = "Use the action specified for each entry in the JSON.";
        public const string ForceDescription = "Create missing entries and update matching entries, even when the JSON says Ignore.";
        public const string FullReseedDescription = "Force create or update and ignore supplied top-level and reference identifiers.";
        public const string ForceWarning = "Existing entities can be changed. Review all planned updates before importing.";
        public const string FullWarning = "Full reseed may create new identifiers or overwrite existing values. Confirm this choice carefully.";
        public const string Preview = "Preview";
        public const string Previewing = "Preparing preview…";
        public const string Executing = "Importing selected entries…";
        public const string PreviewTitle = "Import preview";
        public const string ResultsTitle = "Import results";
        public const string ConfirmTitle = "Confirm import";
        public const string ConfirmFullTitle = "Confirm full reseed";
        public const string ConfirmFullMessage = "Full reseed ignores supplied identifiers and can overwrite existing data. Confirm full reseeding of the selected entries.";
        public const string ConfirmFull = "Confirm full reseed";
        public const string Completed = "Import completed.";
        public const string RunPreviewAgain = "Run a new preview before retrying.";
        public const string Selected = "Selected";
        public const string Total = "Total";
        public const string SelectAll = "Select all importable";
        public const string DeselectAll = "Deselect all";
        public const string FilterStatus = "Filter by status";
        public const string AllStatuses = "All statuses";
        public const string NameKey = "NameKey";
        public const string SeedAction = "Seed action";
        public const string Operation = "Operation";
        public const string Validation = "Validation";
        public const string Details = "Details";
    }

    public static class Export
    {
        public const string SeedJson = "Seed JSON";
        public const string FileName = "Filename";
        public const string SelectedCount = "{0} selected";
        public const string InvalidFileName = "Enter a valid filename.";
        public const string Exporting = "Exporting…";
        public const string SaveFailed = "Unable to save the export file. Try again.";
        public const string Unavailable = "One or more selected {0} items are no longer available.";
        public const string Failed = "Unable to export {0}. Try again.";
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
    }
}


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


