namespace PRLab.Management.Web.Common.Localization;


public static partial class ManagementTexts
{
    public static class Import
    {
        public static string EntryName(int number) => $"Entry {number}";

        public static string TranslatedDescription(string languageCode) => $"{Fields.Description} ({languageCode})";

        public static string StepName(int sequence) => $"Step {sequence}";

        public const string EntityType = "Entity type";
        public const string ChooseFile = "Choose import JSON file";
        public const string ReplaceFile = "Replace import JSON file";
        public const string RemoveFile = "Remove file";
        public const string FileLimit = "JSON files up to 5 MB.";
        public const string FileError = "Unable to read the selected JSON file.";
        public const string Mode = "Execution options";
        public const string Respect = "Respect document operations";
        public const string Force = "Force create or update";
        public const string FullReseed = "Full reseed";
        public const string RespectDescription = "Use the action specified for each entry in the JSON.";

        public const string ForceDescription =
            "Create missing entries and update matching entries, even when the JSON says Ignore.";

        public const string FullReseedDescription =
            "Force create or update and ignore supplied top-level and reference identifiers.";

        public const string ForceWarning =
            "Existing entities can be changed. Review all planned updates before importing.";

        public const string FullWarning =
            "Full reseed may create new identifiers or overwrite existing values. Confirm this choice carefully.";

        public const string Preview = "Preview";
        public const string Previewing = "Preparing preview…";
        public const string Executing = "Importing selected entries…";
        public const string PreviewTitle = "Import preview";
        public const string ResultsTitle = "Import results";
        public const string ConfirmTitle = "Confirm import";
        public const string ConfirmFullTitle = "Confirm full reseed";

        public const string ConfirmFullMessage =
            "Full reseed ignores supplied identifiers and can overwrite existing data. Confirm full reseeding of the selected entries.";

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
        public const string ImportOperation = "Requested operation";
        public const string Operation = "Operation";
        public const string Validation = "Validation";
        public const string Details = "Details";
    }
}