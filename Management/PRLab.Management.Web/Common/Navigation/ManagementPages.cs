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
        NoMatchingResultsMessage = "No equipment matches the filters.",
        LoadingFailedMessage = "Unable to load equipment from the Management API. Check that the backend is running and try refreshing."
    };

    public static ImmutableArray<EntityPageDefinition> EntityNavigationPages { get; } = [Equipment];
}
