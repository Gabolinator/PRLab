using System.Collections.Immutable;
using MudBlazor;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.Navigation;

namespace PRLab.Management.Web.Common.Navigation;

public static class ManagementPages
{
    public static class Home
    {
        public const string Name = "Home";
        public const string BrowserTitle = Name + " | " + ManagementLabels.ApplicationName;
        public const string Route = ManagementRoutes.Home;
        public const string Icon = Icons.Material.Filled.Home;
    }

    public static readonly EntityPageDefinition Equipment = new(
        name: "equipment",
        collectionName: "Equipment",
        searchSubject: "equipment",
        route: ManagementRoutes.Equipment.List,
        icon: Icons.Material.Filled.FitnessCenter)
    {
        Messages = new EntityMessages("equipment")
        {
            NotFound = "Equipment was not found.",
            Deleted = ManagementLabels.Messages.EquipmentDeleted,
            SubmissionConflict = "An equipment with this name already exists.",
            DeleteConflict = ManagementLabels.Messages.EquipmentDeleteConflict
        },
        NoMatchingResultsMessage = "No equipment matches the filters.",
        LoadingFailedMessage = "Unable to load equipment from the Management API. Check that the backend is running and try refreshing."
    };

    public static readonly EntityPageDefinition MovementCategory = new(
        name: "movement category",
        collectionName: "Movement Categories",
        searchSubject: "movement categories",
        route: ManagementRoutes.MovementCategory.List,
        icon: Icons.Material.Filled.Category)
    {
        Messages = new EntityMessages("movement category")
        {
            NotFound = "Movement category was not found.",
            SubmissionConflict = "A movement category with this name already exists.",
            Deleted = "Movement category deleted.",
            DeleteConflict = "Movement category is referenced by movements and cannot be deleted.",
            VisibilityUpdated = "Movement category visibility updated."
        },
        NoMatchingResultsMessage = "No movement categories match the filters.",
        LoadingFailedMessage = "Unable to load movement categories from the Management API. Check that the backend is running and try refreshing."
    };

    public static readonly EntityPageDefinition Muscle = new(
        name: "muscle",
        collectionName: "Muscles",
        searchSubject: "muscles",
        route: ManagementRoutes.Muscle.List,
        icon: Icons.Material.Filled.FitnessCenter)
    {
        Messages = new EntityMessages("muscle")
        {
            NotFound = "Muscle was not found.",
            SubmissionConflict = "A muscle with this name already exists.",
            Deleted = "Muscle deleted.",
            DeleteConflict = "Muscle is referenced by movements or antagonists and cannot be deleted."
        },
        LoadingFailedMessage = "Unable to load muscles from the Management API. Check that the backend is running and try refreshing."
    };

    public static ImmutableArray<EntityPageDefinition> EntityNavigationPages { get; } = [Equipment, MovementCategory, Muscle];

}



