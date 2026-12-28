using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Infrastructure.DB.Context;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.Modularity;
using PRLab.ImportExport.Modularity;
using PRLab.Tests.InfrastructureTests;
using Client = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class WorkoutManagementApiTests
{
    [Fact]
    public async Task DraftFormattingUsesUnsavedContentAndAccessibleExistingBlocksWithoutPersisting()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Draft owner");
        var other = User.New("Other owner");
        database.Db.AddRange(owner, other);
        await database.Db.SaveChangesAsync();
        var users = new TestUsers { Current = owner };
        await using var app = await StartApiAsync(database, users);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementWorkoutsClient(http);
        var saved = await client.CreateWorkoutAsync(CreateWorkout("Saved workout"));
        var draft = new Client.WorkoutDraftDTO
        {
            Name = "Unsaved workout", Description = "Current draft notes",
            Blocks = [new() { Sequence = 1, WorkoutBlockId = saved.Blocks.Single().Block.Id },
                new() { Sequence = 2, Block = new()
                {
                    Name = "Draft block", BlockType = Client.WorkoutBlockType.Custom,
                    RepeatPrescription = new() { RepeatCount = 1 },
                    Segments = [new() { Name = "Draft segment", Sequence = 1, WorkMode = Client.WorkMode.FixedWork,
                        Intent = new() { WorkIntent = Client.WorkIntent.Normal }, ScoreType = Client.WorkoutScoreType.Completed,
                        Steps = [new() { Sequence = 1, StepKind = Client.WorkoutStepKind.Exercise,
                            Prescription = new() { WorkTarget = new() { Value = 12, TargetType = Client.WorkTargetType.Repetitions } } }] }]
                } }]
        };
        var plain = await client.FormatWorkoutDraftAsync(new Client.FormatWorkoutDraftDTO { Workout = draft, Format = "plain-text" });
        plain.Content.Should().Contain("Unsaved workout").And.Contain("Main block").And.Contain("Begin")
            .And.Contain("Draft block").And.Contain("12 reps").And.Contain("Exercise name unavailable");
        var markdown = await client.FormatWorkoutDraftAsync(new Client.FormatWorkoutDraftDTO { Workout = draft, Format = "markdown" });
        markdown.Content.Should().Contain("# Unsaved workout").And.Contain("**12 reps**");

        users.Current = other;
        var unauthorizedReference = await client.FormatWorkoutDraftAsync(new Client.FormatWorkoutDraftDTO { Workout = draft, Format = "plain-text" });
        unauthorizedReference.Content.Should().Contain("details unavailable").And.NotContain("Main block").And.NotContain("Begin");
        users.Current = owner;
        (await client.GetWorkoutAsync(saved.Id)).Name.Should().Be("Saved workout");
        (await database.Db.Workouts.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GeneratedClientPersistsAndReordersNestedContentWithoutChangingIdentifiers()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Workout owner");
        var category = MovementCategory.NewBuiltIn("Workouts", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var exercise = Exercise.FromMovementBuiltIn(movement, 5, WorkTargetType.Repetitions);
        database.Db.AddRange(owner, category, movement, exercise);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var users = new TestUsers { Current = owner };
        await using var app = await StartApiAsync(database, users);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementWorkoutsClient(http);

        var post = CreateWorkout("Training");
        post.Description = new() { Content = "Training plan" };
        post.EstimatedDuration = new() { Expected = TimeSpan.FromMinutes(20) };
        post.Blocks.First().Block!.Segments.First().Steps.Add(new()
        {
            Sequence = 2, StepKind = Client.WorkoutStepKind.Exercise, ExerciseId = exercise.Id,
            Prescription = new()
            {
                WorkTarget = new() { Value = 5, TargetType = Client.WorkTargetType.Repetitions },
                MeasurementOverrides = [new() { Type = Client.MeasurementType.CyclingCadence, Target = new() { Type = Client.MeasurementType.CyclingCadence, Value = 50 } }],
                LoadTarget = new() { Type = Client.LoadTargetType.RateOfPerceivedExertion, Value = 8 },
                RestAfterStep = new() { Policy = Client.RestPolicy.Fixed, Seconds = 30 }
            }
        });
        post.Blocks.First().Block!.Segments.Add(new()
        {
            Name = "Second segment", Sequence = 2, WorkMode = Client.WorkMode.FixedWork,
            Intent = new() { WorkIntent = Client.WorkIntent.Normal }, ScoreType = Client.WorkoutScoreType.Completed,
            Steps = [new() { Sequence = 1, StepKind = Client.WorkoutStepKind.Instruction, Notes = "Finish" }]
        });
        post.Blocks.Add(new() { Sequence = 2, Block = CreateBlock("Second block") });
        var created = await client.CreateWorkoutAsync(post);
        var original = created.Blocks.First();
        var segment = original.Block.Segments.First();
        var instruction = segment.Steps.First();
        var exerciseStep = segment.Steps.Last();
        exerciseStep.Exercise!.Id.Should().Be(exercise.Id.Value);
        exerciseStep.Prescription!.LoadTarget!.Value.Should().Be(8);
        exerciseStep.Prescription.MeasurementOverrides!.Single().Target!.Value.Should().Be(50);
        exerciseStep.Prescription.MeasurementOverrides!.Single().Type.Should().Be(Client.MeasurementType.CyclingCadence);
        (await client.GetMyWorkoutsAsync()).Select(item => item.Id).Should().Contain(created.Id);

        var second = created.Blocks.Last();
        var secondSegment = original.Block.Segments.Last();
        var put = new Client.WorkoutPutDTO
        {
            Name = "Updated training",
            Blocks =
            [
                new() { Id = second.Id, Sequence = 1, WorkoutBlockId = second.Block.Id },
                new()
                {
                    Id = original.Id, Sequence = 2, WorkoutBlockId = original.Block.Id,
                    Block = new()
                    {
                        Name = "Updated block", BlockType = original.Block.BlockType, RepeatPrescription = original.Block.RepeatPrescription,
                        Segments =
                        [
                            new()
                            {
                                Id = secondSegment.Id, Sequence = 1, Name = secondSegment.Name,
                                WorkMode = secondSegment.WorkMode, Intent = secondSegment.Intent, ScoreType = secondSegment.ScoreType
                            },
                            new()
                            {
                                Id = segment.Id, Sequence = 2, Name = "Updated segment", WorkMode = segment.WorkMode,
                                Intent = segment.Intent, ScoreType = segment.ScoreType,
                                Steps =
                                [
                                    new() { Id = exerciseStep.Id, Sequence = 1, StepKind = Client.WorkoutStepKind.Rest,
                                        Rest = new() { Policy = Client.RestPolicy.Fixed, Seconds = 45 } },
                                    new() { Id = instruction.Id, Sequence = 2, StepKind = Client.WorkoutStepKind.Exercise,
                                        ExerciseId = exercise.Id, Prescription = new() { WorkTarget = new() { Value = 10, TargetType = Client.WorkTargetType.Repetitions } } }
                                ]
                            }
                        ]
                    }
                }
            ]
        };
        put.ClearDescription();
        put.ClearEstimatedDuration();
        database.Db.ChangeTracker.Clear();
        var updated = await client.UpdateWorkoutAsync(created.Id, put);
        updated.EstimatedDuration.Should().BeNull();
        updated.Description.Content.Should().BeNullOrEmpty();
        updated.Blocks.Select(assignment => assignment.Id).Should().Equal(second.Id, original.Id);
        var updatedBlock = updated.Blocks.Last().Block;
        updatedBlock.Id.Should().Be(original.Block.Id);
        updatedBlock.Segments.Select(item => item.Id).Should().Equal(secondSegment.Id, segment.Id);
        var updatedSteps = updatedBlock.Segments.Last().Steps.ToArray();
        updatedSteps.Select(step => step.Id).Should().Equal(exerciseStep.Id, instruction.Id);
        updatedSteps[0].StepKind.Should().Be(Client.WorkoutStepKind.Rest);
        updatedSteps[0].Exercise.Should().BeNull();
        updatedSteps[0].Prescription.Should().BeNull();
        updatedSteps[0].Rest!.Seconds.Should().Be(45);
        updatedSteps[1].Exercise!.Id.Should().Be(exercise.Id.Value);
        updatedSteps[1].Prescription!.WorkTarget!.Value.Should().Be(10);

        database.Db.ChangeTracker.Clear();
        var removed = await client.UpdateWorkoutAsync(created.Id, new()
        {
            Name = updated.Name,
            Blocks = []
        });
        removed.Blocks.Should().BeEmpty();
    }

    [Fact]
    public async Task SharedBlockEditsCloneContentAndRetainAssignmentIdentity()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Workout owner");
        var other = User.New("Other owner");
        database.Db.AddRange(owner, other);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var users = new TestUsers { Current = owner };
        await using var app = await StartApiAsync(database, users);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementWorkoutsClient(http);
        var first = await client.CreateWorkoutAsync(CreateWorkout("First"));
        var original = first.Blocks.Single();
        database.Db.ChangeTracker.Clear();
        var second = await client.CreateWorkoutAsync(new()
        {
            Name = "Second", Visibility = Client.VisibilityScope.Public,
            Blocks = [new() { WorkoutBlockId = original.Block.Id, Sequence = 1 }]
        });
        var assignment = second.Blocks.Single();
        assignment.Block.Id.Should().Be(original.Block.Id);

        database.Db.ChangeTracker.Clear();
        var unchanged = await client.UpdateWorkoutAsync(second.Id, new()
        {
            Name = "Second",
            Blocks = [new() { Id = assignment.Id, Sequence = 1, Block = new()
            {
                Name = original.Block.Name, BlockType = original.Block.BlockType, RepeatPrescription = original.Block.RepeatPrescription
            }}]
        });
        unchanged.Blocks.Single().Block.Id.Should().Be(original.Block.Id);

        database.Db.ChangeTracker.Clear();
        var updated = await client.UpdateWorkoutAsync(second.Id, new()
        {
            Name = "Second",
            Blocks = [new() { Id = assignment.Id, Sequence = 1, Block = new()
            {
                Name = "Cloned block", BlockType = original.Block.BlockType, RepeatPrescription = original.Block.RepeatPrescription
            }}]
        });
        updated.Blocks.Single().Id.Should().Be(assignment.Id);
        updated.Blocks.Single().Block.Id.Should().NotBe(original.Block.Id);
        updated.Blocks.Single().Block.Segments.Single().Id.Should().NotBe(original.Block.Segments.Single().Id);
        updated.Blocks.Single().Block.Segments.Single().Steps.Single().Id.Should().NotBe(original.Block.Segments.Single().Steps.Single().Id);
        (await client.GetWorkoutAsync(first.Id)).Blocks.Single().Block.Name.Should().Be(original.Block.Name);

        database.Db.ChangeTracker.Clear();
        var added = await client.AddBlockAsync(second.Id, body: new() { WorkoutBlockId = original.Block.Id });
        var addedAssignment = added.Blocks.Last();
        addedAssignment.Block.Id.Should().Be(original.Block.Id);
        addedAssignment.Sequence.Should().Be(2);
        database.Db.ChangeTracker.Clear();
        var reordered = await client.ReorderBlocksAsync(second.Id, body: new()
        {
            Blocks =
            [
                new() { AssignmentId = addedAssignment.Id, Sequence = 1 },
                new() { AssignmentId = assignment.Id, Sequence = 2 }
            ]
        });
        reordered.Blocks.Select(item => item.Id).Should().Equal(addedAssignment.Id, assignment.Id);
        database.Db.ChangeTracker.Clear();
        var removed = await client.RemoveBlockAsync(second.Id, addedAssignment.Id);
        removed.Blocks.Single().Id.Should().Be(assignment.Id);
        removed.Blocks.Single().Sequence.Should().Be(1);
        await AssertStatusAsync(() => client.UpdateWorkoutAsync(second.Id, new()
        {
            Name = "Second", Blocks = [new() { Id = original.Id, Sequence = 1 }]
        }), 400);

        users.Current = other;
        await AssertStatusAsync(() => client.UpdateWorkoutAsync(second.Id, new() { Name = "Forbidden" }), 403);
        await AssertStatusAsync(() => client.DeleteWorkoutAsync(second.Id), 403);
        users.Current = null;
        await AssertStatusAsync(() => client.UpdateWorkoutAsync(second.Id, new() { Name = "Unauthorized" }), 401);
        users.Current = owner;
        database.Db.ChangeTracker.Clear();
        await client.DeleteWorkoutAsync(second.Id);
        await AssertStatusAsync(() => client.GetWorkoutAsync(second.Id), 404);
        (await client.GetWorkoutAsync(first.Id)).Blocks.Single().Block.Id.Should().Be(original.Block.Id);
    }

    [Fact]
    public async Task PrescriptionUpdatesPreserveOmittedOverridesAndClearExplicitEmptyCollections()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Workout owner");
        var category = MovementCategory.NewBuiltIn("Workouts", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var exercise = Exercise.FromMovementBuiltIn(movement, 5, WorkTargetType.Repetitions);
        var equipment = Equipment.NewBuiltIn("Bench", "Fixture");
        database.Db.AddRange(owner, category, movement, exercise, equipment);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var users = new TestUsers { Current = owner };
        await using var app = await StartApiAsync(database, users);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementWorkoutsClient(http);

        var input = CreateWorkout("Prescription overrides");
        var stepId = exercise.Steps.Single().Id.Value;
        input.Blocks.Single().Block!.Segments.Single().Steps =
        [
            new()
            {
                Sequence = 1, StepKind = Client.WorkoutStepKind.Exercise, ExerciseId = exercise.Id,
                Prescription = new()
                {
                    WorkTarget = new() { TargetType = Client.WorkTargetType.Repetitions, Value = 5 },
                    EquipmentConfigurationOverrides = [new() { Configuration = new() { EquipmentId = equipment.Id, Quantity = 2 } }],
                    ExecutionOverrides = [new() { ExerciseStepId = stepId, ExecutionDetails = new() { Eccentric = new() { DurationSeconds = 2 } } }],
                    AssistanceOverrides = [new() { ExerciseStepId = stepId, Configurations = [new()
                    {
                        Mechanism = Client.AssistanceMechanism.SelfSupport, Effect = Client.AssistanceEffect.Stability
                    }] }]
                }
            }
        ];
        var created = await client.CreateWorkoutAsync(input);
        var assignment = created.Blocks.Single();
        var segment = assignment.Block.Segments.Single();
        var step = segment.Steps.Single();
        var prescription = new Client.WorkoutStepPrescriptionPutDTO
        {
            WorkTarget = new() { TargetType = Client.WorkTargetType.Repetitions, Value = 8 }
        };
        var update = new Client.WorkoutPutDTO
        {
            Name = created.Name,
            Blocks = [new() { Id = assignment.Id, Sequence = 1, Block = new()
            {
                Name = assignment.Block.Name, BlockType = assignment.Block.BlockType, RepeatPrescription = assignment.Block.RepeatPrescription,
                Segments = [new() { Id = segment.Id, Sequence = 1, Name = segment.Name, WorkMode = segment.WorkMode,
                    Intent = segment.Intent, ScoreType = segment.ScoreType,
                    Steps = [new() { Id = step.Id, Sequence = 1, StepKind = Client.WorkoutStepKind.Exercise,
                        ExerciseId = exercise.Id, Prescription = prescription }] }]
            }}]
        };
        database.Db.ChangeTracker.Clear();
        var updated = await client.UpdateWorkoutAsync(created.Id, update);
        var retained = updated.Blocks.Single().Block.Segments.Single().Steps.Single();
        retained.Id.Should().Be(step.Id);
        retained.Prescription!.WorkTarget!.Value.Should().Be(8);
        retained.Prescription.EquipmentConfigurationOverrides.Should().ContainSingle();
        retained.Prescription.ExecutionOverrides.Should().ContainSingle();
        retained.Prescription.AssistanceOverrides.Should().ContainSingle();

        prescription.EquipmentConfigurationOverrides = [];
        prescription.ExecutionOverrides = [];
        prescription.AssistanceOverrides = [];
        database.Db.ChangeTracker.Clear();
        var cleared = (await client.UpdateWorkoutAsync(created.Id, update)).Blocks.Single().Block.Segments.Single().Steps.Single();
        cleared.Id.Should().Be(step.Id);
        cleared.Prescription!.EquipmentConfigurationOverrides.Should().BeEmpty();
        cleared.Prescription.ExecutionOverrides.Should().BeEmpty();
        cleared.Prescription.AssistanceOverrides.Should().BeEmpty();
    }

    [Fact]
    public async Task StaleExclusiveBlockEditCannotModifyAConcurrentlySharedBlock()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var owner = User.New("Workout owner");
        database.Db.Add(owner);
        await database.Db.SaveChangesAsync();
        var repository = new WorkoutRepository(database.Db);
        var first = Workout.NewUserCreated("First workout", Description.None(), owner);
        var block = WorkoutBlock.NewUserCreated("Reusable block", WorkoutBlockType.Custom, owner);
        first.AddBlock(WorkoutBlockAssignment.New(first.Id, block, 1), owner);
        await repository.CreateAsync(first, CancellationToken.None);
        database.Db.ChangeTracker.Clear();

        var stale = (await repository.GetTrackedByIdAsync(first.Id, CancellationToken.None))!;
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>()
            .UseSqlite(database.Db.Database.GetDbConnection()).Options;
        await using (var otherContext = new PRLabPgDBContext(options))
        {
            var existing = (await new WorkoutBlockRepository(otherContext).GetTrackedByIdAsync(block.Id, CancellationToken.None))!;
            var second = Workout.NewUserCreated("Second workout", Description.None(), owner);
            second.AddBlock(WorkoutBlockAssignment.New(second.Id, existing, 1), owner);
            await new WorkoutRepository(otherContext).CreateAsync(second, CancellationToken.None);
        }

        stale.Blocks.Single().WorkoutBlock.Rename("Stale edit", owner);
        Func<Task> save = () => repository.UpdateAsync(stale, CancellationToken.None);
        (await save.Should().ThrowAsync<InvalidOperationException>()).Which.Message.Should().Contain("now shared");
        database.Db.ChangeTracker.Clear();
        (await repository.GetByIdAsync(first.Id, CancellationToken.None))!.Blocks.Single().WorkoutBlock.Name.Should().Be("Reusable block");
    }

    private static Client.WorkoutPostDTO CreateWorkout(string name) => new()
    {
        Name = name, Visibility = Client.VisibilityScope.Private,
        Blocks = [new() { Sequence = 1, Block = CreateBlock("Main block") }]
    };

    private static Client.WorkoutBlockPostDTO CreateBlock(string name) => new()
    {
        Name = name, BlockType = Client.WorkoutBlockType.Custom, RepeatPrescription = new() { RepeatCount = 1 },
        Segments =
        [
            new()
            {
                Name = "Main segment", Sequence = 1, WorkMode = Client.WorkMode.FixedWork,
                Intent = new() { WorkIntent = Client.WorkIntent.Normal }, ScoreType = Client.WorkoutScoreType.Completed,
                Steps = [new() { Sequence = 1, StepKind = Client.WorkoutStepKind.Instruction, Notes = "Begin" }]
            }
        ]
    };

    private static async Task<WebApplication> StartApiAsync(RepositoryTestDatabase database, TestUsers users)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(WorkoutController).Assembly.GetName().Name, EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
        builder.Services.AddInteractiveEntitiesImport();
        builder.Services.AddSwagger();
        builder.Services.AddSingleton(database.Db);
        builder.Services.AddEntitiesRepositories();
        builder.Services.AddSingleton<ICurrentUserService>(users);
        var app = builder.Build();
        app.ConfigureRequestPipeline();
        app.MapEndpoints();
        await app.StartAsync();
        return app;
    }

    private static async Task AssertStatusAsync(Func<Task> action, int status) =>
        (await action.Should().ThrowAsync<Client.ApiException>()).Which.StatusCode.Should().Be(status);

    private sealed class TestUsers : ICurrentUserService
    {
        public User? Current { get; set; }
        public bool IsAuthenticated => Current is not null;
        public UserId GetRequiredUserId() => Current!.Id;
        public Task<User?> GetCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(Current);
        public Task<User> GetRequiredCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(Current!);
    }
}



