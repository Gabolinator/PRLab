using PRLab.Application.Models.Import;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using Management = PRLab.ApiClient.Management;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Results;
using PRLab.ImportExport.Modularity;
using PRLab.Tests.ApplicationTests.Equipment;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Modularity;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.Export.Exporter;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.Infrastructure.DB.Repositories;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.UserServices;
using PRLab.Infrastructure.UserServices.Authentication;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.APITests;

public sealed class EquipmentSeedExportApiTests
{
    [Fact]
    public async Task SelectedEquipmentExportsThroughGeneratedClientAndCanBeSeededAgain()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var user = User.New("Exporter", UserRole.User);
        var other = User.New("Other owner", UserRole.User);
        var barbell = Equipment.NewBuiltIn("Barbell", "A straight bar");
        barbell.AddAlias("BB");
        var dumbbell = Equipment.NewBuiltIn("Dumbbell", "A free weight");
        var privateEquipment = Equipment.NewUserCreated("Private equipment", Description.None(), other);
        database.Db.AddRange(user, other, barbell, dumbbell, privateEquipment);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(EquipmentManagementController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddSingleton(database.Db);
        builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<ICurrentUserService, DevCurrentUserService>();
        builder.Services.AddSelectedEntityExports();
        var authentication = new DevAuthenticationOptions { UserId = user.Id.Value };
        builder.Services.AddSingleton(Options.Create(authentication));
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();

        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Management.ManagementEquipmentClient(http);
        using var file = await client.ExportEquipmentAsync(new Management.EquipmentExportDTO
        {
            EquipmentIds = [dumbbell.Id.Value, barbell.Id.Value, barbell.Id.Value]
        });
        file.Headers["Content-Type"].Single().Should().StartWith("application/json");
        file.Headers["Content-Disposition"].Single().Should().Contain("equipment.import.json");
        using var reader = new StreamReader(file.Stream, Encoding.UTF8);
        var json = await reader.ReadToEndAsync();

        var datasets = new Management.ManagementExportsClient(http);
        var capability = (await datasets.GetExportFormatsAsync()).Should().ContainSingle().Subject;
        capability.Id.Should().Be("import-json");
        capability.Extension.Should().Be(".import.json");
        capability.EntityTypes.Should().HaveCount(6);
        var dataset = new Management.DatasetExportDTO { EntityType = Management.EntityType.Equipment, Format = capability.Id };
        (await datasets.CountDatasetAsync(dataset)).Count.Should().Be(2);
        using (var fullFile = await datasets.ExportDatasetAsync(dataset))
        using (var fullReader = new StreamReader(fullFile.Stream, Encoding.UTF8))
        {
            var exported = JsonEquipmentImportFactory.Deserialize(await fullReader.ReadToEndAsync());
            exported.Select(dto => dto.Name).Should().Equal("Barbell", "Dumbbell");
        }

        dataset.Origin = Management.DataOrigin.BuiltIn;
        dataset.Visibility = Management.VisibilityScope.Public;
        (await datasets.CountDatasetAsync(dataset)).Count.Should().Be(2);
        dataset.OwnerUserId = other.Id.Value;
        (await datasets.CountDatasetAsync(dataset)).Count.Should().Be(0);
        dataset.Origin = null;
        dataset.Visibility = Management.VisibilityScope.Private;
        (await datasets.CountDatasetAsync(dataset)).Count.Should().Be(0);
        dataset.Format = "unknown";
        var unsupported = await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(
            () => datasets.CountDatasetAsync(dataset));
        unsupported.StatusCode.Should().Be(400);

        var exporter = new EquipmentJsonDataExporter(database.Db);
        var allJson = await exporter.ExportJsonAsync();
        var selected = JsonEquipmentImportFactory.Deserialize(json);
        selected.Select(dto => dto.Name).Should().Equal("Barbell", "Dumbbell");
        selected.Should().OnlyContain(dto => dto.Action == ImportOperation.Create);
        var allDtos = JsonEquipmentImportFactory.Deserialize(allJson);
        selected.Select(dto => dto with { Action = ImportOperation.Ignore }).Should().BeEquivalentTo(allDtos.Where(dto => dto.Id == barbell.Id.Value || dto.Id == dumbbell.Id.Value));

        await using var destination = await RepositoryTestDatabase.CreateAsync();
        var seedUser = new DevSystemUserProvider();
        var factory = new JsonEquipmentImportFactory(seedUser, new JsonSource(json));
        var seeder = new EquipmentSeeder(destination.Db, seedUser, factory, new PRLabLogger());
        var result = await seeder.SeedAsync(new SeedExecutionOptions { ActionOverride = ImportOperation.CreateOrUpdate });
        result.ChangeCount.Should().Be(2);
        var roundTrip = await new EquipmentJsonDataExporter(destination.Db).ExportJsonAsync();
        JsonEquipmentImportFactory.Deserialize(roundTrip).Should().BeEquivalentTo(selected.Select(dto => dto with { Action = ImportOperation.Ignore }));

        var invalid = await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(() =>
            client.ExportEquipmentAsync(new Management.EquipmentExportDTO { EquipmentIds = [] }));
        invalid.StatusCode.Should().Be(400);
        foreach (var unavailable in new[] { privateEquipment.Id.Value, Guid.NewGuid() })
        {
            var missing = await Assert.ThrowsAsync<Management.ApiException<Management.ProblemDetails>>(() =>
                client.ExportEquipmentAsync(new Management.EquipmentExportDTO { EquipmentIds = [barbell.Id.Value, unavailable] }));
            missing.StatusCode.Should().Be(404);
        }

        var repository = new EquipmentRepository(database.Db);
        var privateQuery = new ExportEquipmentQuery([privateEquipment.Id]);
        var anonymous = new ExportEquipmentHandler(repository, new CurrentUserProbe(null), exporter);
        (await anonymous.Handle(privateQuery, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Unauthorized);
        var owner = new ExportEquipmentHandler(repository, new CurrentUserProbe(other), exporter);
        (await owner.Handle(privateQuery, default)).Success.Should().BeTrue();
        var administrator = new ExportEquipmentHandler(repository, new CurrentUserProbe(User.New("Admin", UserRole.Admin)), exporter);
        (await administrator.Handle(privateQuery, default)).Success.Should().BeTrue();

        using var scope = app.Services.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<MediatR.ISender>();
        var formats = scope.ServiceProvider.GetServices<PRLab.Application.Features.EntityExport.IDatasetExportFormat>();
        var query = new PRLab.Application.Features.EntityExport.DatasetExportQuery(EntityType.Equipment, capability.Id,
            null, other.Id.Value, VisibilityScope.Private, true);
        var notAuthenticated = new PRLab.Application.Features.EntityExport.DatasetExportHandler(mediator, new CurrentUserProbe(null), formats);
        (await notAuthenticated.Handle(query, default)).Error!.Kind.Should().Be(ApplicationErrorKind.Unauthorized);
        var authorizedOwner = new PRLab.Application.Features.EntityExport.DatasetExportHandler(mediator, new CurrentUserProbe(other), formats);
        (await authorizedOwner.Handle(query, default)).Value!.Count.Should().Be(1);
        var admin = new PRLab.Application.Features.EntityExport.DatasetExportHandler(mediator,
            new CurrentUserProbe(User.New("Dataset admin", UserRole.Admin)), formats);
        (await admin.Handle(query, default)).Value!.Count.Should().Be(1);

        await app.StopAsync();
    }

    private sealed class JsonSource(string json) : ISeedJsonSource
    {
        public string ReadJson(EntityType entity) => json;
    }
}
