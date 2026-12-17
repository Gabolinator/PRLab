using System.Text.Json;
using PRLab.API.DTO.Shared.Serialization;

namespace PRLab.Tests.APITests;

internal static class ApiTestJson
{
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        PRLabJson.Configure(options);
        return options;
    }
}
