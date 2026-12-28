using System.IO.Compression;
using System.Text;
using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Common.Logging;
using PRLab.Common.Utilities;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.ImportExport.Modularity;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.UserServices;
using PRLab.Tests.ApplicationTests.Equipment;
using PRLab.Tests.InfrastructureTests;
using Management = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class WorkoutAnalysisApiTests
{
    [Fact]
    public async Task UploadedProfileAndWorkbookCanBeCorrectedValidatedAndImportedThroughExistingPreview()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var actor = User.New("Analysis admin", UserRole.Admin);
        database.Db.Users.Add(actor);
        await database.Db.SaveChangesAsync();
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(WorkoutAnalysisController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddInteractiveEntitiesImport();
        builder.Services.AddDbContext<PRLabPgDBContext>(options => options.UseSqlite(database.Db.Database.GetDbConnection()));
        builder.Services.AddEntitiesRepositories();
        builder.Configuration["WorkoutImport:MaxWorkbookBytes"] = "32768";
        builder.Configuration["WorkoutImport:MaxProfileBytes"] = "512";
        builder.Services.AddWorkoutImport(builder.Configuration);
        builder.Services.AddSingleton<ICurrentUserService>(new CurrentUserProbe(actor));
        builder.Services.AddSingleton<ISystemUserProvider, DevSystemUserProvider>();
        builder.Services.AddSingleton<IAppLogger, PRLabLogger>();
        builder.Services.AddSingleton<IClock, Clock>();
        await using var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();

        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Management.ManagementWorkoutsClient(http);
        var capabilities = await client.GetAnalysisProfilesAsync();
        capabilities.SupportedExtensions.Should().BeEquivalentTo([".xls", ".xlsx", ".xlsb"]);
        capabilities.MaxProfileBytes.Should().Be(512);
        capabilities.Profiles.Should().Contain(item => item.Id == "default" && item.Error == null);
        using (var configuredSource = CreateWorkbook())
        {
            var configured = await client.AnalyzeWorkoutSourceAsync(new Management.FileParameter(configuredSource, "source.xlsx"), "default");
            configured.Review.Workouts.Should().HaveCount(2);
            var configuredBytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "WorkoutImport", "Profiles", "default.json"));
            configured.Review.Workouts.Should().OnlyContain(item => item.Provenance.ImportProfile == "default" &&
                item.Provenance.ImportProfileFingerprint == Convert.ToHexString(SHA256.HashData(configuredBytes)));
        }
        using (var oversizedWorkbook = new MemoryStream(new byte[32769]))
        {
            var error = await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(() =>
                client.AnalyzeWorkoutSourceAsync(new Management.FileParameter(oversizedWorkbook, "source.xlsx"), "default"));
            error.StatusCode.Should().Be(400);
        }
        using (var oversizedProfile = new MemoryStream(new byte[513]))
        using (var source = CreateWorkbook())
        {
            var error = await Assert.ThrowsAsync<Management.ApiException<Management.ValidationProblemDetails>>(() =>
                client.AnalyzeWorkoutSourceAsync(new Management.FileParameter(source, "source.xlsx"),
                    profileFile: new Management.FileParameter(oversizedProfile, "local.json")));
            error.StatusCode.Should().Be(400);
        }
        var profileBytes = Encoding.UTF8.GetBytes("""
            {"Name":"LocalProfile","SourceProfiles":[{"Type":"Excel","Columns":[
            {"CellIndex":1,"Property":"Exercise"},{"CellIndex":2,"Property":"Details"}]}],
            "Execution":{"PositionMappings":{"Missing movement":{"hold":"Missing position"}}}}
            """);
        using var workbook = CreateWorkbook();
        using var profile = new MemoryStream(profileBytes);
        var result = await client.AnalyzeWorkoutSourceAsync(new Management.FileParameter(workbook, "source.xlsx"),
            profileFile: new Management.FileParameter(profile, "local.json"));
        result.HistoricalDiagnostics.Should().Contain(issue => issue.Message.Contains("Unresolved catalog movement"));
        var review = result.Review;
        review.Workouts.Should().HaveCount(2);
        var workout = review.Workouts.First();
        workout.Blocks.SelectMany(block => block.Block!.Segments!).SelectMany(segment => segment.Steps!)
            .Should().Contain(step => step.ExerciseId == null && step.Prescription != null && step.Prescription.WorkTarget != null &&
                step.Prescription.WorkTarget.Value == 10);
        workout.Provenance.ImportProfile.Should().Be("LocalProfile");
        workout.Provenance.ImportProfileFingerprint.Should().Be(Convert.ToHexString(SHA256.HashData(profileBytes)));
        (await database.Db.Workouts.CountAsync()).Should().Be(0);

        var unresolved = await client.FormatWorkoutReviewAsync(new Management.FormatWorkoutReviewDTO
        { Workout = workout, Format = "plain-text" });
        unresolved.Content.Should().Contain("Exercise name unavailable").And.Contain("10 reps").And.Contain("Select an exercise");
        (await database.Db.Workouts.CountAsync()).Should().Be(0);

        var validation = await client.ValidateWorkoutReviewAsync(review);
        validation.Diagnostics.Should().Contain(issue => issue.IsError);
        workout.Name = "Corrected session";
        workout.Blocks = [new Management.WorkoutBlockAssignmentPutDTO
        {
            Id = Guid.NewGuid(), Sequence = 1, Block = new Management.WorkoutBlockPutDTO
            {
                Name = "Main", BlockType = Management.WorkoutBlockType.Custom,
                RepeatPrescription = new Management.BlockRepeatPrescription { RepeatCount = 1 },
                Segments = [new Management.WorkoutBlockSegmentPutDTO
                {
                    Id = Guid.NewGuid(), Name = "Work", Sequence = 1, WorkMode = Management.WorkMode.FixedWork,
                    Intent = new Management.WorkIntentPrescription { WorkIntent = Management.WorkIntent.Normal },
                    ScoreType = Management.WorkoutScoreType.Completed,
                    Steps = [new Management.WorkoutBlockSegmentStepPutDTO
                    { Id = Guid.NewGuid(), Sequence = 1, StepKind = Management.WorkoutStepKind.Instruction, Notes = "Move well" }]
                }]
            }
        }];
        workout.PendingCorrections = [];
        review.Revision++;
        var formatted = await client.FormatWorkoutReviewAsync(new Management.FormatWorkoutReviewDTO
        { Workout = workout, Format = "markdown" });
        formatted.Content.Should().Contain("# Corrected session").And.Contain("Move well").And.NotContain("Exercise name unavailable");
        (await database.Db.Workouts.CountAsync()).Should().Be(0);
        validation = await client.ValidateWorkoutReviewAsync(review);
        validation.Diagnostics.Should().NotContain(issue => issue.WorkoutId == workout.Id && issue.IsError);
        validation.Diagnostics.Should().Contain(issue => issue.WorkoutId != workout.Id && issue.IsError);
        var invalidReview = System.Text.Json.Nodes.JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(review))!;
        invalidReview["workouts"]![1]!["blocks"] = "invalid nested content";
        var invalidFormat = new System.Text.Json.Nodes.JsonObject
        {
            ["workout"] = invalidReview["workouts"]![1]!.DeepClone(),
            ["format"] = "plain-text"
        };
        using (var response = await http.PostAsync("/api/management/workouts/analysis/format",
            new StringContent(invalidFormat.ToJsonString(), Encoding.UTF8, "application/json")))
        {
            response.StatusCode.Should().Be(System.Net.HttpStatusCode.BadRequest);
            (await response.Content.ReadAsStringAsync()).Should().Contain("Invalid workout fields");
        }
        using (var response = await http.PostAsync("/api/management/workouts/analysis/validate",
            new StringContent(invalidReview.ToJsonString(), Encoding.UTF8, "application/json")))
        {
            response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
            var parsed = System.Text.Json.JsonSerializer.Deserialize<Management.WorkoutReviewValidation>(await response.Content.ReadAsStringAsync())!;
            parsed.Diagnostics.Should().Contain(issue => issue.WorkoutId != workout.Id && issue.IsError);
            parsed.Diagnostics.Should().NotContain(issue => issue.WorkoutId == workout.Id && issue.IsError);
        }
        var generated = await client.GenerateWorkoutReviewAsync(new Management.GenerateWorkoutReviewDTO
        { Review = review, Digest = validation.Digest, SelectedIds = [workout.Id], Preview = true });
        generated.Json.Should().Contain("checkForEquivalentContent").And.Contain("LocalProfile");
        generated.Preview!.Items.Single().Status.Should().Be(Management.ImportItemStatus.Create);
        var preview = await client.PreviewWorkoutImportAsync(new Management.WorkoutImportPreviewDTO
        { Json = generated.Json!, Mode = Management.EntityImportMode.RespectDocumentOperations });
        preview.Items.Single().ItemId.Should().Be(generated.Preview.Items.Single().ItemId);
        (await database.Db.Workouts.CountAsync()).Should().Be(0);
        var ordinaryDocument = System.Text.Json.Nodes.JsonNode.Parse(generated.Json!)!;
        ordinaryDocument["items"]![0]!["data"]!.AsObject().Remove("checkForEquivalentContent");
        var ordinaryJson = ordinaryDocument.ToJsonString();
        var changedPolicy = await client.ExecuteWorkoutImportAsync(new Management.WorkoutImportExecuteDTO
        {
            Json = ordinaryJson, Mode = Management.EntityImportMode.RespectDocumentOperations,
            SelectedItemIds = [preview.Items.Single().ItemId]
        });
        changedPolicy.Committed.Should().BeFalse();
        (await database.Db.Workouts.CountAsync()).Should().Be(0);
        var imported = await client.ExecuteWorkoutImportAsync(new Management.WorkoutImportExecuteDTO
        { Json = generated.Json!, Mode = Management.EntityImportMode.RespectDocumentOperations, SelectedItemIds = [preview.Items.Single().ItemId] });
        imported.Committed.Should().BeTrue();
        database.Db.ChangeTracker.Clear();
        var saved = await database.Db.Workouts.SingleAsync();
        saved.Provenance!.ImportProfileFingerprint.Should().Be(workout.Provenance.ImportProfileFingerprint);
        var duplicate = await client.PreviewWorkoutImportAsync(new Management.WorkoutImportPreviewDTO
        { Json = generated.Json!, Mode = Management.EntityImportMode.RespectDocumentOperations });
        duplicate.Items.Single().Status.Should().Be(Management.ImportItemStatus.Conflict);
        var ordinary = await client.PreviewWorkoutImportAsync(new Management.WorkoutImportPreviewDTO
        { Json = ordinaryJson, Mode = Management.EntityImportMode.RespectDocumentOperations });
        ordinary.Items.Single().Status.Should().Be(Management.ImportItemStatus.Create);

        workout.Name = "Renamed workout";
        workout.Description = "A different description";
        review.Revision++;
        validation = await client.ValidateWorkoutReviewAsync(review);
        var renamed = await client.GenerateWorkoutReviewAsync(new Management.GenerateWorkoutReviewDTO
        { Review = review, Digest = validation.Digest, SelectedIds = [workout.Id], Preview = true });
        renamed.Preview!.Items.Single().Status.Should().Be(Management.ImportItemStatus.Conflict);
        workout.Blocks.Single().Block!.Segments!.Single().Steps!.Single().Notes = "Move quickly";
        review.Revision++;
        validation = await client.ValidateWorkoutReviewAsync(review);
        var corrected = await client.GenerateWorkoutReviewAsync(new Management.GenerateWorkoutReviewDTO
        { Review = review, Digest = validation.Digest, SelectedIds = [workout.Id], Preview = true });
        corrected.Preview!.Items.Single().Status.Should().Be(Management.ImportItemStatus.Create);
        var competing = System.Text.Json.Nodes.JsonNode.Parse(corrected.Json!)!;
        competing["items"]![0]!["data"]!.AsObject().Remove("checkForEquivalentContent");
        var competingJson = competing.ToJsonString();
        var competingPreview = await client.PreviewWorkoutImportAsync(new Management.WorkoutImportPreviewDTO
        { Json = competingJson, Mode = Management.EntityImportMode.RespectDocumentOperations });
        var competingResult = await client.ExecuteWorkoutImportAsync(new Management.WorkoutImportExecuteDTO
        { Json = competingJson, Mode = Management.EntityImportMode.RespectDocumentOperations, SelectedItemIds = [competingPreview.Items.Single().ItemId] });
        competingResult.Committed.Should().BeTrue();
        var stale = await client.ExecuteWorkoutImportAsync(new Management.WorkoutImportExecuteDTO
        { Json = corrected.Json!, Mode = Management.EntityImportMode.RespectDocumentOperations, SelectedItemIds = [corrected.Preview.Items.Single().ItemId] });
        stale.Committed.Should().BeFalse();
        stale.Items.Should().Contain(item => item.Status == Management.ImportItemStatus.Conflict);
        (await database.Db.Workouts.CountAsync()).Should().Be(2);

        using var scope = app.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<PRLab.Application.Features.Workout.IWorkoutAnalysisService>();
        var anonymous = new PRLab.Application.Features.Workout.WorkoutAnalysisRequestHandler(service, new CurrentUserProbe(null));
        (await anonymous.Handle(new PRLab.Application.Features.Workout.GetWorkoutAnalysisProfilesQuery(), default)).Error!.Kind
            .Should().Be(PRLab.Application.Results.ApplicationErrorKind.Unauthorized);
        var regular = new PRLab.Application.Features.Workout.WorkoutAnalysisRequestHandler(service, new CurrentUserProbe(User.New("Regular", UserRole.User)));
        (await regular.Handle(new PRLab.Application.Features.Workout.GetWorkoutAnalysisProfilesQuery(), default)).Error!.Kind
            .Should().Be(PRLab.Application.Results.ApplicationErrorKind.Forbidden);
        await app.StopAsync();
    }

    private static MemoryStream CreateWorkbook()
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            Write("[Content_Types].xml", """
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>
                """);
            Write("_rels/.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>
                """);
            Write("xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Training" sheetId="1" r:id="rId1"/></sheets></workbook>
                """);
            Write("xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>
                """);
            Write("xl/worksheets/sheet1.xml", """
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData><row r="1"><c r="A1" t="inlineStr"><is><t>1.12.2026</t></is></c><c r="B1" t="inlineStr"><is><t>Unknown exercise</t></is></c><c r="C1" t="inlineStr"><is><t>10 reps</t></is></c></row><row r="2"><c r="A2" t="inlineStr"><is><t>2.12.2026</t></is></c><c r="B2" t="inlineStr"><is><t>Another unknown exercise</t></is></c></row></sheetData></worksheet>
                """);
            void Write(string name, string xml)
            {
                using var writer = new StreamWriter(archive.CreateEntry(name).Open());
                writer.Write(xml);
            }
        }
        stream.Position = 0;
        return stream;
    }
}






