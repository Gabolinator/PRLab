using PRLab.Application.Models.Import;
using System.Text.Json;
using System.Text.Json.Nodes;
using PRLab.Application.Models.DB.Seeding;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.Tests.InfrastructureTests;

internal static class ImportDocumentFixture
{
    public static string WrapDataEntries<T>(string entries) where T : EntityImportData
    {
        var array = JsonNode.Parse(entries, documentOptions: new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip })!.AsArray();
        var items = new JsonArray();
        foreach (var element in array)
        {
            if (element is not JsonObject data)
            {
                items.Add(element?.DeepClone());
                continue;
            }
            var clone = (JsonObject)data.DeepClone();
            var operation = clone["Action"]?.ToString() ?? "CreateOrUpdate";
            var id = clone["Id"]?.ToString();
            clone.Remove("Action");
            clone.Remove("Id");
            var item = new JsonObject { ["data"] = clone, ["operation"] = operation };
            if (id is not null) item["updateTargetId"] = id;
            items.Add(item);
        }
        return new JsonObject
        {
            ["format"] = EntityImportJson.Format,
            ["version"] = EntityImportJson.Version,
            ["entityType"] = EntityImportJson.EntityTypeFor<T>().ToString(),
            ["defaults"] = new JsonObject { ["creation"] = new JsonObject { ["origin"] = "BuiltIn", ["visibilityScope"] = "Public" } },
            ["items"] = items
        }.ToJsonString();
    }

    public static string Serialize<T>(IReadOnlyList<T> entities) where T : EntityImportData
    {
        var document = EntityImportJson.FromEntities(entities);
        return EntityImportJson.Write(document with
        {
            Items = document.Items.Select(entry => entry with
            {
                Creation = new EntityCreationPreferences(entry.Data.Origin, entry.Data.OwnerUserId, entry.Data.VisibilityScope),
                UpdateTargetId = string.IsNullOrWhiteSpace(entry.Data.NameKey) || entry.Operation == ImportOperation.Create
                    ? null : entry.Data.Id
            }).ToArray()
        });
    }
}
