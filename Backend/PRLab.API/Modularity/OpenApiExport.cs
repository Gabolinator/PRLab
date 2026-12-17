using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.Swagger;

namespace PRLab.API.Modularity;

public static class OpenApiExport
{
    private const string Command = "--export-openapi";

    public static async Task<bool> TryRunAsync(string[] args)
    {
        var exportRequested = args.Any(argument =>
            argument.Equals(Command, StringComparison.OrdinalIgnoreCase) ||
            argument.StartsWith(Command + "=", StringComparison.OrdinalIgnoreCase));
        if (!exportRequested)
        {
            return false;
        }

        if (args.Length != 2 ||
            args[0] != Command ||
            string.IsNullOrWhiteSpace(args[1]) ||
            args[1].StartsWith("--", StringComparison.Ordinal))
        {
            throw new ArgumentException($"Usage: {Command} <output-directory>");
        }

        await ExportAsync(Path.GetFullPath(args[1]));
        return true;
    }

    private static async Task ExportAsync(string directory)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(Program).Assembly.GetName().Name,
            EnvironmentName = Environments.Production
        });
        builder.Services.AddPRLabControllers();
        builder.Services.AddSwagger();

        await using var app = builder.Build();
        app.MapControllers();
        var provider = app.Services.GetRequiredService<ISwaggerProvider>();

        Directory.CreateDirectory(directory);
        foreach (var documentName in new[] { ApiSurfaceConvention.Management, ApiSurfaceConvention.Consumer })
        {
            var document = provider.GetSwagger(documentName);
            await using var stream = File.Create(Path.Combine(directory, $"{documentName}.json"));
            await using var writer = new StreamWriter(stream) { NewLine = "\n" };
            var json = new OpenApiJsonWriter(writer);
            document.SerializeAsV3(json);
        }
    }
}
