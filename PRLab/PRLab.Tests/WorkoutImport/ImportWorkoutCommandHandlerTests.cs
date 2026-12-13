using PRLab.Application.Interface.UserService;
using PRLab.Application.WorkoutFormatting;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Application.WorkoutImport.Result;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Utilities.Interface;
using PRLab.Infrastructure.Utilities;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;
using PRLab.Tools.Commands.WorkoutImport;
using PRLab.Tools.Model;

namespace PRLab.Tests.WorkoutImport;

public sealed class ImportWorkoutCommandHandlerTests
{
    private readonly IWorkoutFormattingService formatting = new WorkoutFormattingService([new PlainTextWorkoutFormatter()]);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LogsKnownImportFailuresOnce(bool extractionFailure)
    {
        const string message = "The workbook could not be imported.";
        WorkoutImportException failure = extractionFailure
            ? new WorkoutImportExtractionException(message)
            : new WorkoutImportInterpretationException(message);
        var service = new ImportServiceStub(() => Task.FromException<WorkoutImportResult>(failure));
        var materializer = new RecordingMaterializer(_ => throw new InvalidOperationException());
        var logger = new RecordingLogger();
        var handler = new ImportWorkoutCommandHandler(service, materializer, new CurrentUserStub(), new RecordingContextFactory(), logger, formatting);

        await handler.HandleAsync(CreateInput());

        Assert.Equal(message, Assert.Single(logger.Errors));
        Assert.Empty(materializer.ProcessedDates);
    }

    [Fact]
    public async Task LogsIssuesAndContinuesMaterializingTheNextDraft()
    {
        var firstDate = new DateTime(2026, 11, 25);
        var secondDate = firstDate.AddDays(1);
        var provenance = WorkoutImportTestCatalogs.CreateProvenance();
        var service = new ImportServiceStub(() => Task.FromResult(new WorkoutImportResult
        {
            ImportProvenance = provenance,
            ExtractedSource = new ExtractedExcelWorkoutSource
            {
                SourceType = ImportSourceType.File,
                NormalizedText = string.Empty
            },
            Drafts = [new() { Date = firstDate }, new() { Date = secondDate }],
            Validation = new WorkoutImportValidationResult()
        }));
        var failed = WorkoutImportMaterializationResult.Failed(
            [new(WorkoutImportMaterializationIssueCode.NotImplemented, WorkoutImportMaterializationSeverity.Error, "Pending implementation.")]);
        var succeeded = WorkoutImportMaterializationResult.Success(
            Workout.NewImported("Training", Description.None(), User.Admin(), provenance.WithSourceItem("2026-11-26", "ABC")),
            [new(WorkoutImportMaterializationIssueCode.UnresolvedLoadReference, WorkoutImportMaterializationSeverity.Warning, "Check the load reference.")]);
        var materializer = new RecordingMaterializer(draft => draft.Date == firstDate ? failed : succeeded);
        var logger = new RecordingLogger();
        var contextFactory = new RecordingContextFactory();
        var handler = new ImportWorkoutCommandHandler(service, materializer, new CurrentUserStub(), contextFactory, logger, formatting);

        await handler.HandleAsync(CreateInput());

        Assert.Equal(1, contextFactory.CallCount);
        Assert.Same(contextFactory.Context, service.ReceivedContext);
        Assert.Equal(new[] { firstDate, secondDate }, materializer.ProcessedDates);
        Assert.Equal(2, materializer.ReceivedCatalogs.Count);
        Assert.All(materializer.ReceivedCatalogs, catalogs => Assert.Same(contextFactory.Context.Catalogs, catalogs));
        Assert.All(materializer.ReceivedProvenance, received => Assert.Same(provenance, received));
        Assert.Contains(logger.Information, message =>
            message.Contains("Item: 2026-11-26") && message.Contains("SHA-256: ABC"));
        Assert.Contains("2026-11-25 · [NotImplemented] Pending implementation.", Assert.Single(logger.Errors));
        Assert.Contains("2026-11-26 · [UnresolvedLoadReference] Check the load reference.", Assert.Single(logger.Warnings));
        var summary = Assert.Single(logger.Information, message => message.Contains("Workout import materialization completed", StringComparison.Ordinal));
        Assert.Contains("2 workouts processed, 1 succeeded, 1 failed", summary);
    }

    [Fact]
    public async Task UnexpectedErrorsAndCancellationPropagate()
    {
        var unexpected = new InvalidOperationException("Programming error");
        var service = new ImportServiceStub(() => Task.FromException<WorkoutImportResult>(unexpected));
        var materializer = new RecordingMaterializer(_ => throw new InvalidOperationException());
        var logger = new RecordingLogger();
        var contextFactory = new RecordingContextFactory();
        var handler = new ImportWorkoutCommandHandler(service, materializer, new CurrentUserStub(), contextFactory, logger, formatting);

        Assert.Same(unexpected, await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(CreateInput())));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => handler.HandleAsync(CreateInput(), new CancellationToken(canceled: true)));

        Assert.Empty(logger.Errors);
        Assert.Empty(materializer.ProcessedDates);
        Assert.Equal(1, contextFactory.CallCount);
    }

    private static PRToolCommandInputData CreateInput() =>
        new() { Input = ["import-workout", "workout.xlsx"], Command = "import-workout", FilePath = "workout.xlsx" };

    private sealed class ImportServiceStub(Func<Task<WorkoutImportResult>> execute) : IWorkoutImportService
    {
        public WorkoutImportContext? ReceivedContext { get; private set; }

        public Task<WorkoutImportResult> ExtractAndInterpretAsync(
            string filePath,
            string? profile,
            CancellationToken ct = default) =>
            throw new InvalidOperationException("The command should use its existing import context.");

        public Task<WorkoutImportResult> ExtractAndInterpretAsync(
            string filePath,
            WorkoutImportContext context,
            CancellationToken ct = default)
        {
            ReceivedContext = context;
            return execute();
        }

        public Task<WorkoutImportResult> InterpretAsync(
            IExtractedWorkoutSource extractedSource,
            WorkoutImportContext context,
            CancellationToken ct = default) =>
            throw new InvalidOperationException();
    }

    private sealed class RecordingMaterializer(Func<WorkoutImportDraft, WorkoutImportMaterializationResult> execute)
        : IWorkoutImportMaterializer
    {
        public List<DateTime> ProcessedDates { get; } = [];

        public List<WorkoutImportCatalogs> ReceivedCatalogs { get; } = [];
        public List<ImportProvenance> ReceivedProvenance { get; } = [];

        public Task<WorkoutImportMaterializationResult> MaterializeAsync(
            WorkoutImportDraft draft,
            User user,
            WorkoutImportCatalogs catalogs,
            ImportProvenance provenance,
            CancellationToken ct = default)
        {
            ProcessedDates.Add(draft.Date);
            ReceivedCatalogs.Add(catalogs);
            ReceivedProvenance.Add(provenance);
            return Task.FromResult(execute(draft));
        }
    }

    private sealed class RecordingContextFactory : IWorkoutImportContextFactory
    {
        public WorkoutImportContext Context { get; } = new()
        {
            UserId = UserId.New(),
            Profile = new WorkoutImportProfile { Name = "CLI test" },
            Catalogs = WorkoutImportTestCatalogs.CreateEmpty()
        };

        public int CallCount { get; private set; }

        public Task<WorkoutImportContext> CreateAsync(string? profileName = null, CancellationToken ct = default)
        {
            CallCount++;
            return Task.FromResult(Context);
        }
    }

    private sealed class CurrentUserStub : ICurrentUserService
    {
        private readonly User user = User.Admin();

        public bool IsAuthenticated => true;

        public UserId GetRequiredUserId() => user.Id;

        public Task<User?> GetCurrentUserAsync(CancellationToken ct = default) =>
            Task.FromResult<User?>(user);

        public Task<User> GetRequiredCurrentUserAsync(CancellationToken ct = default) =>
            Task.FromResult(user);
    }

    private sealed class RecordingLogger : PRLabLogger, IAppLogger
    {
        public List<string> Errors { get; } = [];
        public List<string> Warnings { get; } = [];
        public List<string> Information { get; } = [];

        void IAppLogger.LogError(string context, string message) => Errors.Add(message);

        void IAppLogger.LogWarning(string context, string message) => Warnings.Add(message);

        void IAppLogger.Log(string context, string message) => Information.Add(message);
    }
}
