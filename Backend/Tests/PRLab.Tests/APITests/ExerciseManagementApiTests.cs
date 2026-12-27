using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using PRLab.API.Controllers.Management;
using PRLab.API.Modularity;
using PRLab.Application.Features.Exercise;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.Access;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Tests.InfrastructureTests;
using Client = PRLab.ApiClient.Management;

namespace PRLab.Tests.APITests;

public sealed class ExerciseManagementApiTests
{
    [Fact]
    public async Task GeneratedClient_ShouldPersistAndReturnAllStepPropertiesAndReplacementMovement()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (first, second) = await CreateMovementsAsync(database, firstLaterality: MovementLaterality.Unilateral);
        var equipment = Equipment.NewBuiltIn("Bench", "Fixture");
        var owner = User.New("Owner");
        database.Db.AddRange(owner, equipment);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var users = new TestUsers { Current = owner };
        await using var app = await StartApiAsync(database, users);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementExercisesClient(http);
        var firstPosition = first.ExecutionPositions.Single().Id.Value;
        var secondPosition = second.ExecutionPositions.Single().Id.Value;
        var post = new Client.ExercisePostDTO
        {
            Name = "Tempo exercise",
            Descriptor = new() { Content = "Original description" },
            Visibility = Client.VisibilityScope.Private,
            Aliases = ["Tempo"],
            Steps =
            [
                new()
                {
                    MovementId = second.Id, Sequence = 2,
                    Target = new() { Value = 3, TargetType = Client.WorkTargetType.Repetitions }
                },
                new()
                {
                    MovementId = first.Id, Sequence = 1,
                    Target = new() { Value = 5, TargetType = Client.WorkTargetType.Repetitions, Scope = Client.WorkTargetScope.PerSide },
                    SideExecution = Client.LateralityExecution.Alternating,
                    MeasurementTargets = [new() { Type = Client.MeasurementType.CyclingCadence, Value = 50 }],
                    LoadTarget = new()
                    {
                        Value = 80, Type = Client.LoadTargetType.RepMax, Unit = Client.LoadUnit.Percent,
                        ReferenceRepMax = 3, LoadReference = new() { Kind = Client.LoadReferenceKind.Movement, MovementId = second.Id }
                    },
                    RestBetweenReps = new() { Policy = Client.RestPolicy.Range, MinimumSeconds = 10, MaximumSeconds = 30 },
                    TransitionAfterStep = new() { Policy = Client.RestPolicy.AsNeeded },
                    ExecutionDetails = new()
                    {
                        Eccentric = new() { DurationSeconds = 3 },
                        PositionExecutions = [new() { PositionId = firstPosition, Intent = Client.RepPositionExecutionIntent.Pause, DurationSeconds = 2 }]
                    },
                    EquipmentConfigurations = [new() { EquipmentId = equipment.Id, Quantity = 1 }],
                    AssistanceConfigurations =
                    [
                        new() { Mechanism = Client.AssistanceMechanism.Equipment, EquipmentId = equipment.Id, Effect = Client.AssistanceEffect.Stability | Client.AssistanceEffect.ForceReduction }
                    ]
                }
            ]
        };

        var created = await client.CreateExerciseAsync(post);
        database.Db.ChangeTracker.Clear();
        var loaded = await client.GetExerciseAsync(created.Id);
        loaded.Description.Content.Should().Be("Original description");
        loaded.Aliases.Should().Equal("Tempo");
        loaded.Visibility.Should().Be(Client.VisibilityScope.Private);
        loaded.Blocks.Select(step => step.Sequence).Should().Equal(1, 2);
        loaded.Blocks.Select(step => step.Movement.Id).Should().Equal(first.Id.Value, second.Id.Value);
        var step = loaded.Blocks.First();
        step.Target.Scope.Should().Be(Client.WorkTargetScope.PerSide);
        step.SideExecution.Should().Be(Client.LateralityExecution.Alternating);
        step.MeasurementTargets!.Single().Value.Should().Be(50);
        step.LoadTarget.ReferenceRepMax.Should().Be(3);
        step.LoadTarget.LoadReference!.MovementId.Should().Be(second.Id.Value);
        step.LoadTarget.Value.Should().Be(80);
        step.RestBetweenReps.Policy.Should().Be(Client.RestPolicy.Range);
        step.RestBetweenReps.MinimumSeconds.Should().Be(10);
        step.RestBetweenReps.MaximumSeconds.Should().Be(30);
        step.TransitionAfterBlock.Policy.Should().Be(Client.RestPolicy.AsNeeded);
        step.ExecutionDetails.Eccentric!.DurationSeconds.Should().Be(3);
        step.ExecutionDetails.PositionExecutions.Should().ContainSingle().Which.PositionId.Should().Be(firstPosition);
        step.EquipmentConfigurations.Should().ContainSingle().Which.EquipmentId.Should().Be(equipment.Id.Value);
        step.AssistanceConfigurations.Should().ContainSingle().Which.EquipmentId.Should().Be(equipment.Id.Value);
        step.AssistanceConfigurations.Single().Effect.Should().Be(Client.AssistanceEffect.Stability | Client.AssistanceEffect.ForceReduction);
        (await client.GetExercisesByMovementAsync(first.Id)).Should().ContainSingle().Which.Id.Should().Be(created.Id);

        var preserved = await client.UpdateExerciseAsync(created.Id, new() { Name = loaded.Name });
        preserved.Aliases.Should().Equal("Tempo");
        preserved.Blocks.Select(item => item.Id).Should().Equal(loaded.Blocks.Select(item => item.Id));

        var updateStep = new Client.ExerciseStepPutDTO
        {
            Id = step.Id, MovementId = second.Id, Sequence = 1,
            Target = new() { Value = 8, TargetType = Client.WorkTargetType.Repetitions, Scope = Client.WorkTargetScope.Left }
        };

        // Existing movement-specific positions cannot silently be transferred to the new movement.
        await AssertStatusAsync(() => client.UpdateExerciseAsync(created.Id,
            new() { Name = "Invalid update", Blocks = [updateStep] }), 400);
        database.Db.ChangeTracker.Clear();
        (await client.GetExerciseAsync(created.Id)).Name.Should().Be("Tempo exercise");

        updateStep.ClearSideExecution();
        updateStep.ExecutionDetails = new()
        {
            PositionExecutions = [new() { PositionId = secondPosition, Intent = Client.RepPositionExecutionIntent.Pause, DurationSeconds = 4 }]
        };
        updateStep.LoadTarget = new() { Type = Client.LoadTargetType.RepMax, Unit = Client.LoadUnit.RM, Value = 5 };
        updateStep.RestBetweenReps = new() { Seconds = 12 };
        updateStep.TransitionAfterStep = new() { Policy = Client.RestPolicy.UntilRecovered };
        var updated = await client.UpdateExerciseAsync(created.Id, new()
        {
            Name = "Updated exercise", Description = new() { Content = "Updated description" },
            Aliases = [], Blocks = [updateStep]
        });
        updated.Blocks.Should().ContainSingle().Which.Id.Should().Be(step.Id);
        database.Db.ChangeTracker.Clear();
        var persisted = await client.GetExerciseAsync(created.Id);
        persisted.Description.Content.Should().Be("Updated description");
        persisted.Aliases.Should().BeEmpty();
        var changed = persisted.Blocks.Should().ContainSingle().Which;
        changed.Id.Should().Be(step.Id);
        changed.Movement.Id.Should().Be(second.Id.Value);
        changed.Target.Scope.Should().Be(Client.WorkTargetScope.Left);
        changed.SideExecution.Should().BeNull();
        changed.MeasurementTargets!.Single().Value.Should().Be(50);
        changed.LoadTarget.ReferenceRepMax.Should().BeNull();
        changed.LoadTarget.Value.Should().Be(5);
        changed.RestBetweenReps.Policy.Should().Be(Client.RestPolicy.Fixed);
        changed.RestBetweenReps.Seconds.Should().Be(12);
        changed.TransitionAfterBlock.Policy.Should().Be(Client.RestPolicy.UntilRecovered);
        changed.ExecutionDetails.PositionExecutions.Should().ContainSingle().Which.PositionId.Should().Be(secondPosition);
        changed.EquipmentConfigurations.Should().ContainSingle();
        changed.AssistanceConfigurations.Should().ContainSingle();
        (await client.GetExercisesByMovementAsync(first.Id)).Should().BeEmpty();
        (await client.GetAllExercisesAsync()).Should().ContainSingle().Which.Id.Should().Be(created.Id);

        updateStep.ClearExecutionDetails();
        updateStep.EquipmentConfigurations = [];
        updateStep.AssistanceConfigurations = [];
        var cleared = await client.UpdateExerciseAsync(created.Id, new() { Name = persisted.Name, Blocks = [updateStep] });
        cleared.Blocks.Single().ExecutionDetails.PositionExecutions.Should().BeEmpty();
        cleared.Blocks.Single().EquipmentConfigurations.Should().BeEmpty();
        cleared.Blocks.Single().AssistanceConfigurations.Should().BeEmpty();

        await AssertStatusAsync(() => client.UpdateExerciseAsync(created.Id, new() { Name = "Invalid", Blocks = [] }), 400);
        database.Db.ChangeTracker.Clear();
        users.Current = null;
        var unchangedSteps = await client.UpdateExerciseAsync(created.Id, new() { Name = "Anonymous ordinary update" });
        unchangedSteps.Blocks.Should().ContainSingle().Which.Id.Should().Be(step.Id);
        await AssertStatusAsync(() => client.CreateExerciseAsync(post), 401);
        users.Current = owner;
        var expandedTargets = new Client.LoadTargetPostDTO[]
        {
            new() { Type = Client.LoadTargetType.ResistanceBand, Value = 2, Unit = Client.LoadUnit.Level },
            new() { Type = Client.LoadTargetType.MachineSetting, Value = 0, Unit = Client.LoadUnit.Level },
            new() { Type = Client.LoadTargetType.RateOfPerceivedExertion, Value = 7.5 },
            new() { Type = Client.LoadTargetType.RepsInReserve, Value = 0 },
            new() { Type = Client.LoadTargetType.PercentageOfOneRepMax, Value = 75, Unit = Client.LoadUnit.Percent,
                LoadReference = new() { Kind = Client.LoadReferenceKind.Named, Name = "Back squat" } }
        };
        var expanded = await client.CreateExerciseAsync(new()
        {
            Name = "Expanded loads", Visibility = Client.VisibilityScope.Private,
            Steps = expandedTargets.Select((target, index) => new Client.ExerciseStepPostDTO
            {
                MovementId = first.Id, Sequence = index + 1,
                Target = new() { Value = 5, TargetType = Client.WorkTargetType.Repetitions },
                LoadTarget = target
            }).ToArray()
        });
        database.Db.ChangeTracker.Clear();
        var expandedDetails = await client.GetExerciseAsync(expanded.Id);
        expandedDetails.Blocks.Select(item => item.LoadTarget.Type).Should().Equal(expandedTargets.Select(item => item.Type));
        expandedDetails.Blocks.Select(item => item.LoadTarget.Value).Should().Equal(expandedTargets.Select(item => item.Value));
        expandedDetails.Blocks.Last().LoadTarget.ReferenceRepMax.Should().Be(1);
        expandedDetails.Blocks.Last().LoadTarget.LoadReference!.Name.Should().Be("Back squat");
        await app.StopAsync();
    }

    [Fact]
    public async Task Delete_ShouldEnforceOwnershipDependenciesAndSoftDelete()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (movement, _) = await CreateMovementsAsync(database);
        var owner = User.New("Owner");
        var other = User.New("Other");
        var dependent = Exercise.FromMovementUserCreated(movement, 5, WorkTargetType.Repetitions, owner);
        dependent.UpdateVisibility(VisibilityInfo.Private(), owner);
        var free = Exercise.FromMovementBuiltIn(movement);
        free.Rename("Unreferenced exercise");
        var publicExercise = Exercise.NewUserCreated("Public exercise", "Fixture", owner, VisibilityScope.Public);
        publicExercise.AddStep(movement.Id, 5, WorkTargetType.Repetitions);
        var block = WorkoutBlock.NewBuiltIn("Block", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Segment", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, dependent, 1));
        block.AddSegment(segment);
        var workout = Workout.NewBuiltIn("Workout", "Fixture");
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        database.Db.AddRange(owner, other, dependent, free, publicExercise, workout);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var users = new TestUsers();
        await using var app = await StartApiAsync(database, users);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementExercisesClient(http);
        await AssertStatusAsync(() => client.DeleteExerciseAsync(publicExercise.Id), 401);
        users.Current = other;
        await AssertStatusAsync(() => client.DeleteExerciseAsync(publicExercise.Id), 403);
        await AssertStatusAsync(() => client.DeleteExerciseAsync(dependent.Id), 404);
        users.Current = owner;
        await AssertStatusAsync(() => client.DeleteExerciseAsync(dependent.Id), 409);
        await client.DeleteExerciseAsync(publicExercise.Id);
        users.Current = User.Admin();
        await client.DeleteExerciseAsync(free.Id);
        await AssertStatusAsync(() => client.GetExerciseAsync(publicExercise.Id), 404);
        (await client.GetAllExercisesAsync()).Should().ContainSingle().Which.Id.Should().Be(dependent.Id.Value);
        database.Db.ChangeTracker.Clear();
        var deleted = (await database.Db.Exercises.FindAsync(publicExercise.Id))!;
        deleted.Audit.IsDeleted.Should().BeTrue();
        deleted.Audit.DeletedBy.Should().Be(owner.Id);
        await app.StopAsync();
    }

    [Fact]
    public async Task ManagementMutation_ShouldProtectWorkoutOverridesAndLoadReferences()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var (first, second) = await CreateMovementsAsync(database);
        var owner = User.New("Owner");
        var exercise = Exercise.NewUserCreated("Exercise", "Fixture", owner);
        exercise.AddStep(first.Id, 5, WorkTargetType.Repetitions);
        var referenceExercise = Exercise.NewUserCreated("Load reference", "Fixture", owner);
        referenceExercise.AddStep(first.Id, 5, WorkTargetType.Repetitions);
        var referencedByExercise = Exercise.NewUserCreated("Exercise load reference", "Fixture", owner);
        referencedByExercise.AddStep(first.Id, 1, WorkTargetType.Repetitions);
        var referencing = Exercise.NewUserCreated("Referencing exercise", "Fixture", owner);
        referencing.AddStep(first.Id, WorkTarget.ForReps(5), LoadTarget.RepMax(5, LoadReference.Exercise(referencedByExercise.Id)));
        database.Db.AddRange(owner, exercise, referenceExercise, referencedByExercise, referencing);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        exercise = (await new ExerciseRepository(database.Db).GetTrackedByIdAsync(exercise.Id, default))!;
        var stepId = exercise.Steps.Single().Id;
        var positionId = first.ExecutionPositions.Single().Id;
        var block = WorkoutBlock.NewBuiltIn("Block", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Segment", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1,
            WorkoutStepPrescription.New(
                executionOverrides:
                [
                    new RepExecutionOverride(stepId, RepExecutionDetails.New(positionExecutions:
                        [RepPositionExecutionDetails.New(positionId, RepPositionExecutionIntent.Pause, 2)]))
                ],
                partition: WorkPartitionPrescription.VariableRepeats(
                    [WorkRepeatPrescription.New(1, loadTarget: LoadTarget.RepMax(5, LoadReference.Exercise(referenceExercise.Id)))]))));
        block.AddSegment(segment);
        var workout = Workout.NewBuiltIn("Workout", "Fixture");
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        database.Db.Add(workout);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var users = new TestUsers { Current = owner };
        await using var app = await StartApiAsync(database, users);
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        var client = new Client.ManagementExercisesClient(http);

        await AssertStatusAsync(() => client.DeleteExerciseAsync(referenceExercise.Id), 409);
        await AssertStatusAsync(() => client.DeleteExerciseAsync(referencedByExercise.Id), 409);
        await AssertStatusAsync(() => client.UpdateExerciseAsync(exercise.Id, new()
        {
            Name = "Invalid movement replacement",
            Blocks = [new() { Id = stepId, MovementId = second.Id, Sequence = 1, Target = new() { Value = 5, TargetType = Client.WorkTargetType.Repetitions } }]
        }), 409);
        database.Db.ChangeTracker.Clear();
        var persisted = await client.GetExerciseAsync(exercise.Id);
        persisted.Name.Should().Be("Exercise");
        persisted.Blocks.Should().ContainSingle().Which.Movement.Id.Should().Be(first.Id.Value);

        await AssertStatusAsync(() => client.CreateExerciseAsync(new()
        {
            Name = "Missing movement", Visibility = Client.VisibilityScope.Private,
            Steps = [new() { MovementId = Guid.NewGuid(), Sequence = 1, Target = new() { Value = 5, TargetType = Client.WorkTargetType.Repetitions } }]
        }), 400);
        await AssertStatusAsync(() => client.CreateExerciseAsync(new() { Name = "Empty", Visibility = Client.VisibilityScope.Private, Steps = [] }), 400);
        await AssertStatusAsync(() => client.CreateExerciseAsync(new()
        {
            Name = "Null step", Visibility = Client.VisibilityScope.Private, Steps = [null!]
        }), 400);
        var aliasFailure = await Assert.ThrowsAsync<Client.ApiException<Client.ValidationProblemDetails>>(() =>
            client.UpdateExerciseAsync(exercise.Id, new() { Name = "Invalid aliases", Aliases = ["EX", "e-x"] }));
        aliasFailure.StatusCode.Should().Be(400);
        aliasFailure.Result.Errors.Should().ContainKey("aliases");
        (await client.GetAllExercisesAsync()).Should().HaveCount(4);
        await app.StopAsync();
    }

    [Fact]
    public async Task Controller_ShouldDispatchDeleteCommandAndPropagateCancellation()
    {
        var probe = new DeletionProbe();
        using var provider = new ServiceCollection()
            .AddPRLabApplication()
            .AddSingleton<IRequestHandler<DeleteExerciseCommand, Result<bool>>>(probe)
            .BuildServiceProvider();
        var controller = new ExerciseController(provider.GetRequiredService<ISender>());
        using var cancellation = new CancellationTokenSource();
        var id = Guid.NewGuid();

        (await controller.DeleteExercise(id, cancellation.Token)).Should().BeOfType<NoContentResult>();
        probe.Command.Should().Be(new DeleteExerciseCommand(new ExerciseId(id)));
        probe.Token.Should().Be(cancellation.Token);
    }

    private static async Task<(Movement First, Movement Second)> CreateMovementsAsync(RepositoryTestDatabase database,
        MovementLaterality firstLaterality = MovementLaterality.Bilateral)
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var first = Movement.NewBuiltIn("First movement", category.Id, "Fixture", WorkTargetType.Repetitions, firstLaterality);
        var second = Movement.NewBuiltIn("Second movement", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        first.AddExecutionPosition("First position", MovementPositionType.Intermediate, true, false);
        second.AddExecutionPosition("Second position", MovementPositionType.Intermediate, true, false);
        database.Db.AddRange(category, first, second);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        return (first, second);
    }

    private static async Task<WebApplication> StartApiAsync(RepositoryTestDatabase database, TestUsers users)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(ExerciseController).Assembly.GetName().Name,
            EnvironmentName = "Production"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddPRLabControllers();
        builder.Services.AddPRLabApplication();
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

    private sealed class DeletionProbe : IRequestHandler<DeleteExerciseCommand, Result<bool>>
    {
        public DeleteExerciseCommand? Command { get; private set; }
        public CancellationToken Token { get; private set; }
        public Task<Result<bool>> Handle(DeleteExerciseCommand request, CancellationToken cancellationToken)
        {
            Command = request;
            Token = cancellationToken;
            return Task.FromResult(Result<bool>.SuccessResult(true));
        }
    }
}
