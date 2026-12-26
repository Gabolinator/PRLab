using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Import;

namespace PRLab.Management.Web.Components.Common.Import;

public partial class PRLabImportPreferences
{
    [Inject] private IServiceProvider Services { get; set; } = default!;
    [Parameter, EditorRequired] public EntityImportFile File { get; set; } = default!;
    [Parameter] public EntityType? EntityType { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback<EntityImportFile?> FileChanged { get; set; }

    private JsonObject? document;
    private string? loadedJson;
    private int? entryIndex;
    private ImportOperation? operation;
    private DataOrigin? origin;
    private Guid? owner;
    private VisibilityScope? visibility;
    private Guid? updateTarget;
    private VisibilityScope? updateVisibility;
    private IReadOnlyCollection<UserGetDTO> users = [];
    private string? lookupError;
    private bool usersLoaded;

    private JsonArray Entries => document?["items"] as JsonArray ?? [];

    protected override async Task OnParametersSetAsync()
    {
        if (File.Json == loadedJson) return;
        loadedJson = File.Json;
        try
        {
            document = JsonNode.Parse(File.Json, new JsonNodeOptions { PropertyNameCaseInsensitive = true },
                new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip }) as JsonObject;
            if (document?["format"]?.GetValue<string>() != "prlab-import" || document["items"] is not JsonArray)
                document = null;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            document = null;
        }
        SelectEntry(null);
        if (document is not null && EntityType != PRLab.ApiClient.Management.EntityType.Muscle && !usersLoaded)
            await LoadUsersAsync();
    }

    private async Task LoadUsersAsync()
    {
        if (Services.GetService(typeof(IManagementUsersClient)) is not IManagementUsersClient client) return;
        try
        {
            users = (await client.ListUsersAsync()).OrderBy(user => user.Name).ToArray();
            usersLoaded = true;
            lookupError = null;
        }
        catch (ApiException)
        {
            lookupError = "Unable to load destination users.";
        }
    }

    private void SelectEntry(int? index)
    {
        entryIndex = index;
        var preferences = index is { } selected ? Entries[selected] as JsonObject : document?["defaults"] as JsonObject;
        var creation = preferences?["creation"] as JsonObject;
        operation = ReadEnum<ImportOperation>(preferences?["operation"]);
        origin = ReadEnum<DataOrigin>(creation?["origin"]);
        owner = ReadGuid(creation?["ownerUserId"]);
        visibility = ReadEnum<VisibilityScope>(creation?["visibilityScope"]);
        updateTarget = ReadGuid(preferences?["updateTargetId"]);
        updateVisibility = ReadEnum<VisibilityScope>(preferences?["updateVisibility"]);
    }

    private string EntryName(int index) => (Entries[index] as JsonObject)?["data"] is JsonObject data
        ? $"{index + 1}. {data["name"]?.ToString() ?? "Unnamed entry"}" : $"Entry {index + 1}";

    private async Task ApplyAsync()
    {
        if (document is null) return;
        var preferences = entryIndex is { } index ? Entries[index] as JsonObject : document["defaults"] as JsonObject;
        if (preferences is null)
        {
            preferences = new JsonObject();
            document["defaults"] = preferences;
        }
        Set(preferences, "operation", operation?.ToString());
        if (EntityType != PRLab.ApiClient.Management.EntityType.Muscle)
        {
            var creation = preferences["creation"] as JsonObject ?? new JsonObject();
            if (creation.Parent is null) preferences["creation"] = creation;
            Set(creation, "origin", origin?.ToString());
            Set(creation, "ownerUserId", origin == DataOrigin.BuiltIn ? null : owner?.ToString());
            Set(creation, "visibilityScope", visibility?.ToString());
        }
        if (entryIndex is not null)
        {
            Set(preferences, "updateTargetId", updateTarget?.ToString());
            Set(preferences, "updateVisibility", updateVisibility?.ToString());
        }
        await FileChanged.InvokeAsync(File with { Json = document.ToJsonString() });
    }

    private static T? ReadEnum<T>(JsonNode? node) where T : struct, Enum =>
        Enum.TryParse<T>(node?.ToString(), true, out var value) ? value : null;

    private static Guid? ReadGuid(JsonNode? node) => Guid.TryParse(node?.ToString(), out var value) ? value : null;

    private static void Set(JsonObject target, string property, string? value)
    {
        if (value is null) target.Remove(property);
        else target[property] = value;
    }
}
