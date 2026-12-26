using System.Collections.Immutable;
using MudBlazor;
using PRLab.Management.Web.Common.Icons;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Config;
using PRLab.Management.Web.Models.Navigation;

namespace PRLab.Management.Web.Common.Navigation;

public static class ManagementPages
{
    public static class Home
    {
        public const string Name = "Home";
        public const string BrowserTitle = Name + " | " + ManagementTexts.ApplicationName;
        public const string Route = ManagementRoutes.Home;
        public static readonly string Icon = PRLabIcons.Pages.Home;
    }

    public static class Export
    {
        public const string Name = "Export";
        public const string BrowserTitle = Name + " | " + ManagementTexts.ApplicationName;
        public const string Route = ManagementRoutes.Export;
        public static readonly string Icon = PRLabIcons.Actions.Export;
    }

    public static class Import
    {
        public const string Name = "Import";
        public const string BrowserTitle = Name + " | " + ManagementTexts.ApplicationName;
        public const string Route = ManagementRoutes.Import.Page;
        public static readonly string Icon = PRLabIcons.Pages.Import;
    }

    public static readonly EntityPageDefinition Equipment = new(
        name: "equipment",
        collectionName: "Equipment",
        searchSubject: "equipment",
        route: ManagementRoutes.Equipment.List,
        icon: PRLabIcons.Pages.Equipment)
    {
        Messages = new EntityMessages("equipment")
        {
            NotFound = "Equipment was not found.",
            Deleted = "Equipment deleted.",
            SubmissionConflict = "An equipment with this name already exists.",
            DeleteConflict = "Equipment is referenced by other entities and cannot be deleted."
        },
        NoMatchingResultsMessage = "No equipment matches the filters.",
        LoadingFailedMessage = "Unable to load equipment from the Management API. Check that the backend is running and try refreshing."
    };

    public static readonly EntityPageDefinition MovementCategory = new(
        name: "movement category",
        collectionName: "Movement Categories",
        searchSubject: "movement categories",
        route: ManagementRoutes.MovementCategory.List,
        icon: PRLabIcons.Pages.MovementCategory)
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
        icon: PRLabIcons.Pages.Muscle)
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

    public static readonly EntityPageDefinition Movement = new(
        name: "movement",
        collectionName: "Movements",
        searchSubject: "movements",
        route: ManagementRoutes.Movement.List,
        icon: PRLabIcons.Pages.Movement)
    {
        Messages = new EntityMessages("movement")
        {
            NotFound = "Movement was not found.",
            SubmissionConflict = "A movement with this name already exists.",
            Deleted = "Movement deleted."
        }
    };
    
    public static readonly EntityPageDefinition Exercise = new(
        name: "exercise",
        collectionName: "Exercises",
        searchSubject: "exercises",
        route: ManagementRoutes.Exercise.List,
        icon: PRLabIcons.Pages.Exercise)
    {
        Messages = new EntityMessages("exercise")
        {
            NotFound = "Exercise was not found.",
            SubmissionConflict = "An exercise with this name already exists.",
            Deleted = "Exercise deleted."
        }
    };
    
    public static readonly EntityPageDefinition Workout = new(
        name: "workout",
        collectionName: "Workouts",
        searchSubject: "workouts",
        route: ManagementRoutes.Workout.List,
        icon: PRLabIcons.Pages.Workout)
    {
        Messages = new EntityMessages("workout")
        {
            NotFound = "Workout was not found.",
            SubmissionConflict = "A workout with this name already exists.",
            Deleted = "Workout deleted."
        }
    };

    public static ImmutableArray<EntityPageDefinition> EntityNavigationPages { get; } = [Equipment, MovementCategory, Muscle, Movement, Exercise, Workout];

}
