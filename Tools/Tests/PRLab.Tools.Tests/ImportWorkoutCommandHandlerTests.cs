using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.UserService;
using PRLab.Application.WorkoutFingerprinting;
using PRLab.Formatting.Formatters.PlainText;
using PRLab.Formatting.Services;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.DuplicateDetection;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Application.WorkoutImport.Persistence;
using PRLab.Application.WorkoutImport.Result;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Model.Join;

using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Common.Logging;
using PRLab.Infrastructure.WorkoutImport.Context;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;
using PRLab.Tests.InfrastructureTests;
using PRLab.Tools.Commands;
using PRLab.Tools.Commands.WorkoutImport;
using PRLab.Tools.Config;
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
        var handler = new ImportWorkoutCommandHandler(service, materializer, new CurrentUserStub(), new RecordingContextFactory(), logger, formatting, null!);

        await handler.HandleAsync(CreateInput());

        Assert.Equal(message, Assert.Single(logger.Errors));
        Assert.Empty(materializer.ProcessedDates);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LogsIssuesAndSavesOnlySuccessfulDraftsWhenRequested(bool persist)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var firstDate = new DateTime(2026, 11, 25);
        var secondDate = firstDate.AddDays(1);
        var provenance = WorkoutImportTestCatalogs.CreateProvenance();
        var service = CreateImportService(provenance, new() { Date = firstDate }, new() { Date = secondDate });
        var failed = WorkoutImportMaterializationResult.Failed(
            [new(WorkoutImportMaterializationIssueCode.NotImplemented, WorkoutImportMaterializationSeverity.Error, "Pending implementation.")]);
        var succeeded = WorkoutImportMaterializationResult.Success(
            Workout.NewImported("Training", Description.None(), User.Admin(), provenance.WithSourceItem("2026-11-26", "ABC")),
            [new(WorkoutImportMaterializationIssueCode.UnresolvedLoadReference, WorkoutImportMaterializationSeverity.Warning, "Check the load reference.")]);
        var materializer = new RecordingMaterializer(draft => draft.Date == firstDate ? failed : succeeded);
        var logger = new RecordingLogger();
        var contextFactory = new RecordingContextFactory();
        var handler = new ImportWorkoutCommandHandler(
            service, materializer, new CurrentUserStub(), contextFactory, logger, formatting,
            CreatePersistenceService(new WorkoutRepository(database.Db)));

        await handler.HandleAsync(CreateInput(persist));

        Assert.Equal(1, contextFactory.CallCount);
        Assert.Equal("crossfit-coach", contextFactory.ReceivedProfile);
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
        Assert.Equal(persist ? 1 : 0, await database.Db.Workouts.CountAsync());
        Assert.Contains(logger.Information, message => message.Contains(persist ? "1 saved, 0 failed" : "Dry run."));
    }

    [Fact]
    public async Task UnexpectedErrorsAndCancellationPropagate()
    {
        var unexpected = new InvalidOperationException("Programming error");
        var service = new ImportServiceStub(() => Task.FromException<WorkoutImportResult>(unexpected));
        var materializer = new RecordingMaterializer(_ => throw new InvalidOperationException());
        var logger = new RecordingLogger();
        var contextFactory = new RecordingContextFactory();
        var handler = new ImportWorkoutCommandHandler(service, materializer, new CurrentUserStub(), contextFactory, logger, formatting, null!);

        Assert.Same(unexpected, await Assert.ThrowsAsync<InvalidOperationException>(
            () => handler.HandleAsync(CreateInput())));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => handler.HandleAsync(CreateInput(), new CancellationToken(canceled: true)));

        Assert.Empty(logger.Errors);
        Assert.Empty(materializer.ProcessedDates);
        Assert.Equal(1, contextFactory.CallCount);
    }

    [Fact]
    public async Task RollsBackFailedWorkoutAndPersistsTheNextCompleteAggregate()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        var repository = new WorkoutRepository(db);
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var equipment = Equipment.NewBuiltIn("Plyometric Box", "Fixture");
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), movement: movement,
            equipmentConfigurations: [EquipmentConfiguration.New(equipment.Id)]);
        db.AddRange(category, movement, equipment, exercise);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        // Fail at the database after EF has started inserting the aggregate.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER reject_workout_step BEFORE INSERT ON "WorkoutBlockSegmentStep"
            WHEN NEW."Notes" = 'reject this step'
            BEGIN SELECT RAISE(ABORT, 'fixture rejected workout step'); END;
            """);
        var catalogs = await new WorkoutImportCatalogProvider(db).GetAsync();
        var trackedExercise = catalogs.Exercises.GetRequiredById(exercise.Id);

        var userService = new CurrentUserStub();
        var user = await userService.GetRequiredCurrentUserAsync();
        var source = WorkoutImportTestCatalogs.CreateProvenance();
        var failing = CreateWorkout(trackedExercise, equipment.Id, user, source.WithSourceItem("failed"), "reject this step");
        var accepted = CreateWorkout(trackedExercise, equipment.Id, user, source.WithSourceItem("accepted", "A1"), "record timing");
        var firstDate = new DateTime(2026, 11, 25);
        var service = CreateImportService(source, new() { Date = firstDate }, new() { Date = firstDate.AddDays(1) });
        var materializer = new RecordingMaterializer(draft =>
            WorkoutImportMaterializationResult.Success(draft.Date == firstDate ? failing : accepted, []));
        var logger = new RecordingLogger();
        var handler = new ImportWorkoutCommandHandler(
            service, materializer, userService, new RecordingContextFactory(catalogs), logger, formatting,
            CreatePersistenceService(repository));

        await handler.HandleAsync(CreateInput(persist: true));

        Assert.Contains("fixture rejected workout step", Assert.Single(logger.Errors));
        Assert.Contains(logger.Information, message => message.Contains("2 workouts processed, 2 succeeded, 0 failed"));
        Assert.Contains(logger.Information, message => message.Contains("1 saved, 1 failed"));
        db.ChangeTracker.Clear();
        Assert.Equal(1, await db.Workouts.CountAsync());
        Assert.Equal(2, await db.WorkoutBlocks.CountAsync());
        Assert.Equal(2, await db.WorkoutBlockAssignments.CountAsync());
        Assert.Equal(4, await db.WorkoutBlockSegments.CountAsync());
        Assert.Equal(8, await db.WorkoutBlockSegmentSteps.CountAsync());
        Assert.Equal(1, await db.Exercises.CountAsync());
        Assert.Equal(1, await db.Movements.CountAsync());
        Assert.Equal(1, await db.Equipments.CountAsync());

        var stored = Assert.IsType<Workout>(await repository.GetByIdAsync(accepted.Id, default));
        Assert.Equal(accepted.Provenance, stored.Provenance);
        Assert.Equal(accepted.Description.GetContent(), stored.Description.GetContent());
        Assert.Equal(accepted.Ownership, stored.Ownership);
        Assert.Equal(accepted.Visibility, stored.Visibility);
        Assert.Equal(accepted.Blocks.Select(assignment => assignment.Id), stored.Blocks.Select(assignment => assignment.Id));
        Assert.Equal(new[] { 1, 2 }, stored.Blocks.Select(assignment => assignment.Sequence));
        var expectedPrescription = CreatePrescription(Assert.Single(trackedExercise.Steps).Id, equipment.Id);
        Assert.All(stored.Blocks, assignment =>
        {
            var block = assignment.WorkoutBlock;
            Assert.Equal(2, block.BlockRepeatPrescription.RepeatCount);
            Assert.Equal(accepted.Ownership, block.Ownership);
            Assert.Equal(accepted.Visibility, block.Visibility);
            Assert.Equal(new[] { 1, 2 }, block.Segments.Select(segment => segment.Sequence));
            Assert.All(block.Segments, segment =>
            {
                var steps = segment.Steps.ToArray();
                Assert.Equal(new[] { 1, 2 }, steps.Select(step => step.Sequence));
                Assert.Equal(exercise.Id, steps[0].Exercise?.Id);
                Assert.Equal(expectedPrescription, steps[0].Prescription);
                Assert.Equal("record timing", steps[0].Notes);
                Assert.Equal(RestTarget.Fixed(60), steps[1].Rest);
            });
        });
    }

    private static Workout CreateWorkout(
        Exercise exercise, EquipmentId equipmentId, User user, ImportProvenance provenance, string notes)
    {
        var workout = Workout.NewImported("Training", Description.New("Imported training"), user, provenance);
        var exerciseStepId = Assert.Single(exercise.Steps).Id;
        foreach (var blockSequence in new[] { 1, 2 })
        {
            var block = WorkoutBlock.NewImported($"Strength {blockSequence}", WorkoutBlockType.Strength, user, BlockRepeatPrescription.Repeat(2));
            foreach (var segmentSequence in new[] { 1, 2 })
            {
                var segment = WorkoutBlockSegment.FixedWork(block.Id, $"Squat {segmentSequence}", segmentSequence, WorkIntent.Normal);
                var prescription = CreatePrescription(exerciseStepId, equipmentId);
                segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, prescription, notes));
                segment.AddStep(WorkoutBlockSegmentStep.NewRestStep(segment.Id, RestTarget.Fixed(60), 2));
                block.AddSegment(segment);
            }

            workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, blockSequence));
        }

        return workout;
    }

    [Fact]
    public async Task ReportsAndSkipsRepeatedIdenticalItemsInOnePersistentImport()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var repository = new WorkoutRepository(database.Db);
        var userService = new CurrentUserStub();
        var user = await userService.GetRequiredCurrentUserAsync();
        var source = WorkoutImportTestCatalogs.CreateProvenance();
        var first = new WorkoutImportDraft { Date = new DateTime(2026, 11, 25), SourceItemIdentifier = "first" };
        var second = first with { SourceItemIdentifier = "second" };
        var saved = Workout.NewImported("First", Description.None(), user,
            source.WithSourceItem("first", sourceItemDate: DateOnly.FromDateTime(first.Date)));
        var repeated = Workout.NewImported("Second", Description.None(), user,
            source.WithSourceItem("second", sourceItemDate: DateOnly.FromDateTime(second.Date)));
        var service = CreateImportService(source, first, second);
        var materializer = new RecordingMaterializer(draft =>
            WorkoutImportMaterializationResult.Success(ReferenceEquals(draft, first) ? saved : repeated, []));
        var logger = new RecordingLogger();
        var handler = new ImportWorkoutCommandHandler(
            service, materializer, userService, new RecordingContextFactory(), logger, formatting, CreatePersistenceService(repository));

        await handler.HandleAsync(CreateInput(persist: true));

        Assert.Equal(saved.Id, Assert.Single(await repository.ListAsync(default)).Id);
        Assert.Contains(logger.Information, message => message.Contains($"Skipped duplicate of workout {saved.Id}"));
        Assert.Contains(logger.Information, message => message.Contains("1 saved, 0 failed, 1 duplicates skipped"));
        Assert.Empty(logger.Errors);
    }

    private static WorkoutImportPersistenceService CreatePersistenceService(WorkoutRepository repository) =>
        new(new WorkoutImportDuplicateDetector(repository, new WorkoutFingerprintService()), repository);

    private static WorkoutStepPrescription CreatePrescription(ExerciseStepsId exerciseStepId, EquipmentId equipmentId) =>
        WorkoutStepPrescription.New(
            workTarget: WorkTarget.ForReps(5),
            loadTarget: LoadTarget.ExternalLoad(40, LoadUnit.Kilogram),
            restAfterStep: RestTarget.Fixed(30),
            equipmentConfigurationOverrides:
            [
                new EquipmentConfigurationOverride(EquipmentConfiguration.New(equipmentId, quantity: 2), exerciseStepId)
            ],
            executionOverrides:
            [
                new RepExecutionOverride(exerciseStepId, RepExecutionDetails.New(
                    concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive)))
            ],
            assistanceOverrides:
            [
                new WorkoutAssistanceOverride(exerciseStepId,
                    [AssistanceConfiguration.New(AssistanceMechanism.SelfSupport, equipmentId: equipmentId, instructions: "Hand on box")])
            ]);

    private static ImportServiceStub CreateImportService(ImportProvenance provenance, params WorkoutImportDraft[] drafts) =>
        new(() => Task.FromResult(new WorkoutImportResult
        {
            ImportProvenance = provenance,
            ExtractedSource = new ExtractedExcelWorkoutSource
            {
                SourceType = ImportSourceType.File,
                NormalizedText = string.Empty
            },
            Drafts = drafts,
            Validation = new WorkoutImportValidationResult()
        }));

    private static PRToolCommandInputData CreateInput(bool persist = false)
    {
        string[] args = persist
            ? ["import-workout", "workout.xlsx", "--profile", "crossfit-coach", "--persist"]
            : ["import-workout", "workout.xlsx", "--profile", "crossfit-coach"];
        var config = PRToolConfig.FromOptions(new PRToolOptions { Commands = [ToolCommands.ImportWorkout] });
        return PRToolCommandInputData.FromInput(args, config);
    }

    private sealed class ImportServiceStub(Func<Task<WorkoutImportResult>> execute) : IWorkoutImportService
    {
        public Task<WorkoutImportResult> ExtractAndInterpretAsync(WorkoutImportSource source, WorkoutImportContext context, CancellationToken ct = default) => execute();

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

    private sealed class RecordingContextFactory(WorkoutImportCatalogs? catalogs = null) : IWorkoutImportContextFactory
    {
        public WorkoutImportContext Context { get; } = new()
        {
            UserId = UserId.New(),
            Profile = new WorkoutImportProfile { Name = "CLI test" },
            Catalogs = catalogs ?? WorkoutImportTestCatalogs.CreateEmpty()
        };

        public int CallCount { get; private set; }

        public string? ReceivedProfile { get; private set; }

        public Task<WorkoutImportContext> CreateAsync(string? profileName = null, CancellationToken ct = default)
        {
            CallCount++;
            ReceivedProfile = profileName;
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
