using PRLab.Management.Web.Common.Localization;

namespace PRLab.Management.Web.Models.Navigation;

public sealed record EntityPageDefinition
{
    public string Name { get; }
    public string CollectionName { get; }
    public string SearchSubject { get; }
    public string Route { get; }
    public string Icon { get; }
    public string BrowserTitle { get; init; }
    public string SearchPlaceholder { get; init; }
    public string LoadingMessage { get; init; }
    public string EmptyMessage { get; init; }
    public string NoMatchingResultsMessage { get; init; }
    public string LoadingFailedMessage { get; init; }
    public string CreateTitle { get; init; }
    public string EditTitle { get; init; }
    public EntityMessages Messages { get; init; }
    public string CreateBrowserTitle => $"{CreateTitle} | {ManagementLabels.ApplicationName}";
    public string EditBrowserTitle => $"{EditTitle} | {ManagementLabels.ApplicationName}";
    public string CreatedMessage => $"Successfully created {Name}.";
    public string UpdatedMessage => $"Successfully updated {Name}.";

    public EntityPageDefinition(
        string name,
        string collectionName,
        string searchSubject,
        string route,
        string icon)
    {
        Name = name;
        CollectionName = collectionName;
        SearchSubject = searchSubject;
        Route = route;
        Icon = icon;
        Messages = new EntityMessages(name);
        BrowserTitle = $"{collectionName} | {ManagementLabels.ApplicationName}";
        SearchPlaceholder = $"Search {searchSubject}...";
        LoadingMessage = $"Loading {searchSubject}…";
        EmptyMessage = $"No {searchSubject} found.";
        NoMatchingResultsMessage = $"No matching {searchSubject} found.";
        LoadingFailedMessage = $"Unable to load {searchSubject}. Try again.";
        CreateTitle = $"{ManagementLabels.Actions.Create} {name}";
        EditTitle = $"{ManagementLabels.Actions.Edit} {name}";
    }
}
