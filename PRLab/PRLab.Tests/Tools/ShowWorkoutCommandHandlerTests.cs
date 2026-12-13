using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.UserService;
using PRLab.Application.WorkoutFormatting;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Utilities.Interface;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.Utilities;
using PRLab.Tests.InfrastructureTests;
using PRLab.Tests.WorkoutImport;
using PRLab.Tools;
using PRLab.Tools.Commands;
using PRLab.Tools.Config;
using PRLab.Tools.Model;

namespace PRLab.Tests.Tools;

public sealed class ShowWorkoutCommandHandlerTests
{
    private static readonly PRToolConfig Config = PRToolConfig.FromOptions(new PRToolOptions());
    private readonly WorkoutFormattingService formatter = new([new PlainTextWorkoutFormatter()]);

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task RejectsMissingMalformedAndEmptyIdsBeforeLookingUpTheUser(string? id)
    {
        var logger = new RecordingLogger();
        var handler = new ShowWorkoutCommandHandler(null!, null!, null!, formatter, logger);

        await handler.HandleAsync(ParseCommand(id));

        Assert.Contains("valid Workout ID", Assert.Single(logger.Warnings));
        Assert.Empty(logger.Information);
        Assert.Empty(logger.Errors);
    }

    [Theory]
    [InlineData(VisibilityScope.Public, true)]
    [InlineData(VisibilityScope.Private, false)]
    [InlineData(VisibilityScope.Shared, false)]
    [InlineData(null, false)]
    public async Task ShowsPublicWorkoutsAndGivesTheSameResponseForInaccessibleAndMissingWorkouts(
        VisibilityScope? scope, bool expectedVisible)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        var repository = new WorkoutRepository(db);
        var id = WorkoutId.New();
        if (scope is { } visibilityScope)
        {
            var workout = Workout.NewImported(
                "Other athlete's Workout",
                Description.None(),
                User.New("Owner"),
                WorkoutImportTestCatalogs.CreateProvenance(),
                visibilityScope);
            await repository.CreateAsync(workout, default);
            id = workout.Id;
        }

        var logger = new RecordingLogger();
        var handler = new ShowWorkoutCommandHandler(
            repository, new EquipmentRepository(db), new CurrentUserStub(User.Admin()), formatter, logger);

        await handler.HandleAsync(ParseCommand(id.ToString()));

        Assert.Empty(logger.Errors);
        if (expectedVisible)
        {
            Assert.Empty(logger.Warnings);
            Assert.Contains(logger.Information, message => message.Text.Contains("Other athlete's Workout"));
        }
        else
        {
            Assert.Equal($"Workout '{id}' is unavailable to the current user.", Assert.Single(logger.Warnings));
            Assert.Empty(logger.Information);
        }
    }

    [Fact]
    public async Task ReportsRetrievalErrorsWithoutDisplayingTheWorkout()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        await db.DisposeAsync();
        var logger = new RecordingLogger();
        var handler = new ShowWorkoutCommandHandler(
            new WorkoutRepository(db), null!, new CurrentUserStub(User.Admin()), formatter, logger);

        await handler.HandleAsync(ParseCommand(WorkoutId.New().ToString()));

        Assert.Contains("Could not display Workout", Assert.Single(logger.Errors));
        Assert.Empty(logger.Information);
    }

    [Fact]
    public async Task DispatchDisplaysTheCompleteStoredWorkoutAndLogsProvenanceSeparately()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        var user = User.New("Athlete");
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn(
            "Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var bottom = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        var box = Equipment.NewBuiltIn("Plyometric Box", "Fixture");
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), movement: movement,
            equipmentConfigurations: [EquipmentConfiguration.New(box.Id)]);
        db.AddRange(category, movement, box, exercise);
        await db.SaveChangesAsync();

        var exerciseStep = Assert.Single(exercise.Steps);
        var execution = RepExecutionDetails.New(
            concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive),
            positionExecutions: [RepPositionExecutionDetails.New(bottom.Id, RepPositionExecutionIntent.Pause, 2)]);
        var prescription = WorkoutStepPrescription.New(
            workTarget: WorkTarget.ForReps(5),
            loadTarget: LoadTarget.ExternalLoad(40, LoadUnit.Kilogram),
            restAfterStep: RestTarget.Fixed(30),
            equipmentConfigurationOverrides:
            [
                new EquipmentConfigurationOverride(EquipmentConfiguration.New(box.Id, quantity: 2), exerciseStep.Id)
            ],
            executionOverrides: [new RepExecutionOverride(exerciseStep.Id, execution)],
            assistanceOverrides:
            [
                new WorkoutAssistanceOverride(exerciseStep.Id,
                    [AssistanceConfiguration.New(AssistanceMechanism.SelfSupport, equipmentId: box.Id, instructions: "Hand on box")])
            ]);
        var provenance = WorkoutImportTestCatalogs.CreateProvenance().WithSourceItem("2026-11-23", "TEST-FINGERPRINT");
        var workout = Workout.NewImported("Training", Description.New("Today's work"), user, provenance);
        var block = WorkoutBlock.NewImported("Strength", WorkoutBlockType.Strength, user, BlockRepeatPrescription.Repeat(2));
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Squat work", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, prescription));
        segment.AddStep(WorkoutBlockSegmentStep.NewRestStep(segment.Id, RestTarget.Fixed(60), 2));
        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));

        var expected = formatter.FormatWorkout(workout, equipmentNames: new Dictionary<EquipmentId, string> { [box.Id] = box.Name });
        var repository = new WorkoutRepository(db);
        await repository.CreateAsync(workout, default);
        db.ChangeTracker.Clear();

        var logger = new RecordingLogger();
        var show = new ShowWorkoutCommandHandler(
            repository, new EquipmentRepository(db), new CurrentUserStub(user), formatter, logger);
        using var services = new ServiceCollection().BuildServiceProvider();
        var dispatcher = new ToolCommandHandler(logger, new ToolCommandUsageLogger(services, logger), null!, null!, null!, show);

        await dispatcher.HandleAsync(ParseCommand(workout.Id.ToString()), Config);

        var stored = Assert.IsType<Workout>(await repository.GetByIdAsync(workout.Id, default));
        var storedSegment = Assert.Single(Assert.Single(stored.Blocks).WorkoutBlock.Segments);
        Assert.Equal(prescription, storedSegment.Steps.Single(step => step.Sequence == 1).Prescription);
        Assert.Equal(RestTarget.Fixed(60), storedSegment.Steps.Single(step => step.Sequence == 2).Rest);
        Assert.Empty(logger.Errors);
        Assert.Empty(logger.Warnings);
        Assert.Collection(logger.Information, diagnostic =>
        {
            Assert.Equal("Workout import provenance", diagnostic.Context);
            Assert.Contains("TEST-FINGERPRINT", diagnostic.Text);
        }, output =>
        {
            Assert.Equal(nameof(ShowWorkoutCommandHandler), output.Context);
            Assert.Equal($"{Environment.NewLine}{expected}", output.Text);
            Assert.Contains("5 reps @ 40 kg", output.Text);
            Assert.Contains("2 × Plyometric Box", output.Text);
            Assert.Contains("Pause at Bottom for 2 s", output.Text);
            Assert.Contains("Hand on box", output.Text);
            Assert.DoesNotContain("TEST-FINGERPRINT", output.Text);
        });
    }

    private static PRToolCommandInputData ParseCommand(string? id) =>
        PRToolCommandInputData.FromInput(id is null ? ["show-workout"] : ["show-workout", id], Config);

    private sealed class CurrentUserStub(User user) : ICurrentUserService
    {
        public bool IsAuthenticated => true;

        public UserId GetRequiredUserId() => user.Id;

        public Task<User?> GetCurrentUserAsync(CancellationToken ct = default) => Task.FromResult<User?>(user);

        public Task<User> GetRequiredCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(user);
    }

    private sealed class RecordingLogger : PRLabLogger, IAppLogger
    {
        public List<(string Context, string Text)> Information { get; } = [];
        public List<string> Errors { get; } = [];
        public List<string> Warnings { get; } = [];

        void IAppLogger.Log(string context, string message) => Information.Add((context, message));
        void IAppLogger.LogError(string context, string message) => Errors.Add(message);
        void IAppLogger.LogWarning(string context, string message) => Warnings.Add(message);
    }
}
