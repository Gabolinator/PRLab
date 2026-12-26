using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.UserService;
using PRLab.Common.Logging;
using PRLab.ImportExport.Export;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.Modularity;
using PRLab.Infrastructure.UserServices;
using PRLab.Tests.InfrastructureTests;
using PRLab.Tools;
using PRLab.Tools.Commands;
using PRLab.Tools.Config;
using PRLab.Tools.Model;

namespace PRLab.Tests.Tools;

public sealed class SeedCommandIntegrationTests
{
    [Fact]
    public async Task SeedAndExportCommandsUseSharedCatalogAgainstIsolatedDatabase()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var folder = Directory.CreateTempSubdirectory("prlab-tool-seed-");
        var originalInput = Console.In;

        try
        {
            foreach (var fileName in SeedFileNames.FileNamePerEntity.Values)
            {
                File.Copy(Path.Combine(AppContext.BaseDirectory, "SeedData", fileName), Path.Combine(folder.FullName, fileName));
            }

            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Seeding:Source"] = "JsonFiles",
                ["Seeding:SeedFileDirectory"] = folder.FullName
            }).Build();
            var logger = new PRLabLogger();
            using var services = new ServiceCollection()
                .AddSingleton(database.Db)
                .AddSingleton<ISystemUserProvider, DevSystemUserProvider>()
                .AddSingleton<IAppLogger>(logger)
                .AddDataSeeding(configuration, logger)
                .BuildServiceProvider();
            using var scope = services.CreateScope();
            var usage = new ToolCommandUsageLogger(scope.ServiceProvider, logger);
            var export = new ExportSeedToolCommandHandler(scope.ServiceProvider, logger, usage);
            var seed = new SeedToolCommandHandler(scope.ServiceProvider, logger, usage, export);
            var handler = new ToolCommandHandler(logger, usage, seed, export, null!, null!);
            var config = PRToolConfig.FromOptions(new PRToolOptions
            {
                Commands = [ToolCommands.Seed, ToolCommands.Export],
                Targets = SeedFileNames.FileNamePerEntity.Keys.ToArray()
            });

            Console.SetIn(new StringReader("y\ny\n"));
            await handler.HandleAsync(PRToolCommandInputData.FromInput(["seed", "all", "--force-reseed"], config), config);

            foreach (var entity in SeedFileNames.FileNamePerEntity.Keys)
            {
                var target = SeedReferences.GetEntityAlias(entity);
                var path = Path.Combine(folder.FullName, target + ".export.json");
                await handler.HandleAsync(PRToolCommandInputData.FromInput(["export-seed", target, path], config), config);
                using var json = JsonDocument.Parse(await File.ReadAllTextAsync(path));
                json.RootElement.GetProperty("items").GetArrayLength().Should().BeGreaterThan(0);
            }

            Console.SetIn(new StringReader(string.Join("\n", Enumerable.Repeat("y", 6))));
            await handler.HandleAsync(PRToolCommandInputData.FromInput(["export-seed", "all"], config), config);
            Console.SetIn(new StringReader(string.Empty));
            await handler.HandleAsync(PRToolCommandInputData.FromInput(["seed", "all"], config), config);
            foreach (var entity in SeedFileNames.FileNamePerEntity.Keys)
            {
                var target = SeedReferences.GetEntityAlias(entity);
                var defaultJson = await File.ReadAllTextAsync(Path.Combine(folder.FullName, SeedFileNames.GetSeedFileNameForEntity(entity)));
                var individualJson = await File.ReadAllTextAsync(Path.Combine(folder.FullName, target + ".export.json"));
                defaultJson.Should().Be(individualJson);
                await handler.HandleAsync(PRToolCommandInputData.FromInput(["seed", target], config), config);
            }
        }
        finally
        {
            Console.SetIn(originalInput);
            folder.Delete(recursive: true);
        }
    }
}
