using PRLab.Application.Features.EntityImport;
using PRLab.Application.Models.Import;
using FluentAssertions;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.Workout;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Tests.ApplicationTests.Equipment;

namespace PRLab.Tests.ApplicationTests;

public sealed class WorkoutSeedImportRequestHandlerTests
{
    [Theory]
    [InlineData(null, ApplicationErrorKind.Unauthorized)]
    [InlineData(UserRole.User, ApplicationErrorKind.Forbidden)]
    [InlineData(UserRole.Coach, ApplicationErrorKind.Forbidden)]
    public async Task PreviewAndExecutionRequireAnAdministrator(UserRole? role, ApplicationErrorKind expected)
    {
        var service = new ImportProbe();
        var handler = new WorkoutImportRequestHandler(service, new CurrentUserProbe(role is { } value ? User.New("Caller", value) : null));
        var preview = await handler.Handle(new PreviewWorkoutImportQuery("[]", EntityImportMode.RespectDocumentOperations), default);
        var execution = await handler.Handle(new ExecuteWorkoutImportCommand("[]", EntityImportMode.RespectDocumentOperations, ["selected"]), default);
        preview.Error!.Kind.Should().Be(expected);
        execution.Error!.Kind.Should().Be(expected);
        service.Calls.Should().Be(0);
    }

    [Theory]
    [InlineData(EntityImportMode.RespectDocumentOperations)]
    [InlineData(EntityImportMode.CreateOrUpdate)]
    [InlineData(EntityImportMode.FullReseed)]
    public async Task AdministratorRequestsPassContentSelectionModeAndCancellationToTheImporter(EntityImportMode mode)
    {
        var service = new ImportProbe();
        var handler = new WorkoutImportRequestHandler(service, new CurrentUserProbe(User.New("Admin", UserRole.Admin)));
        using var cancellation = new CancellationTokenSource();
        (await handler.Handle(new PreviewWorkoutImportQuery("content", mode), cancellation.Token)).Success.Should().BeTrue();
        (await handler.Handle(new ExecuteWorkoutImportCommand("content", mode, ["selected"]), cancellation.Token)).Success.Should().BeTrue();
        service.Calls.Should().Be(2);
        service.Json.Should().Be("content");
        service.Selected.Should().Equal("selected");
        service.Token.Should().Be(cancellation.Token);
        service.Options!.IgnoreTopLevelIds.Should().Be(mode == EntityImportMode.FullReseed);
        service.Options.IgnoreReferenceIds.Should().Be(mode == EntityImportMode.FullReseed);
        service.Options.ActionOverride.Should().Be(mode == EntityImportMode.RespectDocumentOperations ? null : PRLab.Application.Models.Import.ImportOperation.CreateOrUpdate);
    }

    [Fact]
    public async Task InvalidModeNeverCallsTheImporter()
    {
        var service = new ImportProbe();
        var handler = new WorkoutImportRequestHandler(service, new CurrentUserProbe(User.New("Admin", UserRole.Admin)));
        var mode = (EntityImportMode)999;
        (await handler.Handle(new PreviewWorkoutImportQuery("[]", mode), default)).Error!.Kind.Should().Be(ApplicationErrorKind.Validation);
        (await handler.Handle(new ExecuteWorkoutImportCommand("[]", mode, []), default)).Error!.Kind.Should().Be(ApplicationErrorKind.Validation);
        service.Calls.Should().Be(0);
    }

    private sealed class ImportProbe : IWorkoutImportService
    {
        public int Calls { get; private set; }
        public string? Json { get; private set; }
        public ImportExecutionOptions? Options { get; private set; }
        public IReadOnlyCollection<string> Selected { get; private set; } = [];
        public CancellationToken Token { get; private set; }

        public Task<WorkoutImportPreviewResult> PreviewAsync(string json, ImportExecutionOptions options, CancellationToken ct)
        {
            Capture(json, options, ct);
            return Task.FromResult(new WorkoutImportPreviewResult([], []));
        }

        public Task<WorkoutImportBatchResult> ExecuteAsync(string json, ImportExecutionOptions options, IReadOnlyCollection<string> ids, CancellationToken ct)
        {
            Capture(json, options, ct);
            Selected = ids;
            return Task.FromResult(new WorkoutImportBatchResult(true, [], []));
        }

        private void Capture(string json, ImportExecutionOptions options, CancellationToken ct)
        {
            Calls++;
            Json = json;
            Options = options;
            Token = ct;
        }
    }
}
