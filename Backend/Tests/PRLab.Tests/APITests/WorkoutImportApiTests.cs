using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Common.Logging;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.Modularity;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.Modularity;
using PRLab.Tests.InfrastructureTests;
using Management = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class WorkoutImportApiTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DevelopmentAdministratorCanPreviewExecuteAndExport(bool existingDevelopmentUser)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        if (existingDevelopmentUser)
        {
            database.Db.Users.Add(PredefinedUsers.Development.Create(role: UserRole.User));
            await database.Db.SaveChangesAsync();
            database.Db.ChangeTracker.Clear();
        }

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(WorkoutController).Assembly.GetName().Name,
            EnvironmentName = Environments.Development
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddSwagger();
        builder.Services.AddPRLabApplication();
        builder.Services.AddInteractiveEntitiesImport();
        builder.Services.AddWorkoutImport(builder.Configuration);
        builder.Services.AddSingleton<PRLab.Common.Utilities.IClock, PRLab.Common.Utilities.Clock>();
        builder.Services.AddSelectedEntityExports();
        builder.Services.AddDbContext<PRLabPgDBContext>(options => options.UseSqlite(database.Db.Database.GetDbConnection()));
        builder.Services.AddEntitiesRepositories();
        builder.Services.AddUserServices(builder.Environment.IsDevelopment(), builder.Configuration);
        builder.Services.AddSingleton<IAppLogger, PRLabLogger>();
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.Initialize(new PRLabLogger());
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var user = await scope.ServiceProvider.GetRequiredService<ICurrentUserService>().GetRequiredCurrentUserAsync();
            user.Id.Should().Be(PredefinedUsers.Development.Id);
            user.Role.Should().Be(UserRole.Admin);
        }
        await app.StartAsync();
        try
        {
            using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            var client = new Management.ManagementWorkoutsClient(http);
            const string json = """{"format":"prlab-import","version":1,"entityType":"Workout","defaults":{"creation":{"origin":"BuiltIn","visibilityScope":"Public"}},"items":[{"operation":"Ignore","data":{"Name":"Strength","Blocks":[{"Sequence":1,"Block":{"Name":"Main","BlockType":"Strength","BlockRepeatPrescription":{"RepeatCount":1},"Segments":[{"Name":"Work","Sequence":1,"WorkMode":"FixedWork","Steps":[{"Sequence":1,"StepKind":"Instruction","Notes":"Move well"}]}]}}]}},{"operation":"Ignore","data":{"Name":"Cardio","Blocks":[{"Sequence":1,"Block":{"Name":"Main","BlockType":"Conditioning","BlockRepeatPrescription":{"RepeatCount":1},"Segments":[{"Name":"Work","Sequence":1,"WorkMode":"FixedWork","Steps":[{"Sequence":1,"StepKind":"Instruction","Notes":"Move well"}]}]}}]}}]}""";
            var mode = Management.EntityImportMode.CreateOrUpdate;
            var invalid = await client.PreviewWorkoutImportAsync(new Management.WorkoutImportPreviewDTO { Json = """{"format":"prlab-import","version":1,"entityType":"Workout","items":[null]}""", Mode = mode });
            invalid.Items.Single().Status.Should().Be(Management.ImportItemStatus.Invalid);
            invalid.Items.Single().Errors.Should().NotBeEmpty();
            var preview = await client.PreviewWorkoutImportAsync(new Management.WorkoutImportPreviewDTO { Json = json, Mode = mode });
            preview.Errors.Should().BeEmpty();
            preview.Items.Select(item => item.Status).Should().Equal(Management.ImportItemStatus.Create, Management.ImportItemStatus.Create);
            (await database.Db.Workouts.CountAsync()).Should().Be(0);
            var result = await client.ExecuteWorkoutImportAsync(new Management.WorkoutImportExecuteDTO
            {
                Json = json, Mode = mode, SelectedItemIds = [preview.Items.First().ItemId]
            });
            result.Committed.Should().BeTrue();
            result.Items.Select(item => item.Status).Should().Equal(Management.ImportItemStatus.Create, Management.ImportItemStatus.NotSelected);
            var entity = await database.Db.Workouts.SingleAsync();
            entity.Name.Should().Be("Strength");
            result.Items.First().Resolved!.Id.Should().Be(entity.Id.Value);
            (await database.Db.SeedHistory.CountAsync()).Should().Be(0);

            using var exported = await client.ExportWorkoutAsync(new Management.EntityExportDTO { EntityIds = [entity.Id.Value] });
            using var reader = new StreamReader(exported.Stream);
            (await reader.ReadToEndAsync()).Should().Contain("Strength");
        }
        finally
        {
            await app.StopAsync();
        }
    }
}
