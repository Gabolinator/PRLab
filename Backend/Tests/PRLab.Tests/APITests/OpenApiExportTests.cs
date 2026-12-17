using System.Text.Json;
using PRLab.API.Modularity;

namespace PRLab.Tests.APITests;

public sealed class OpenApiExportTests
{
    [Fact]
    public async Task IgnoresNormalStartupArguments()
    {
        Assert.False(await OpenApiExport.TryRunAsync([]));
        Assert.False(await OpenApiExport.TryRunAsync(["--urls", "http://localhost:5008"]));
    }

    [Fact]
    public async Task ExportsBothSurfaceDocuments()
    {
        var directory = Directory.CreateTempSubdirectory("prlab-openapi-");
        try
        {
            Assert.True(await OpenApiExport.TryRunAsync(["--export-openapi", directory.FullName]));
            using var management = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory.FullName, "management.json")));
            using var consumer = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory.FullName, "consumer.json")));
            Assert.All(management.RootElement.GetProperty("paths").EnumerateObject(),
                path => Assert.StartsWith("/api/management/", path.Name));
            Assert.Equal(2, consumer.RootElement.GetProperty("paths").EnumerateObject().Count());
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("--export-openapi")]
    [InlineData("--export-openapi", " ")]
    [InlineData("--export-openapi", "--urls")]
    [InlineData("--export-openapi=output")]
    [InlineData("--export-openapi", "output", "extra")]
    [InlineData("--urls", "http://localhost:5008", "--export-openapi", "output")]
    public async Task RejectsMalformedExportInsteadOfFallingThrough(params string[] args)
    {
        var error = await Assert.ThrowsAsync<ArgumentException>(() => OpenApiExport.TryRunAsync(args));
        Assert.Contains("--export-openapi <output-directory>", error.Message);
    }
}
