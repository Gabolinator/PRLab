using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Modularity;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Shared.Exercise.Relation;
using PRLab.API.Controllers.Management;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.DTO.Management.Exercise.Relation;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.APITests;

public sealed class IntrinsicExecutionApiTests
{
    [Fact]
    public async Task CreatesReadsPreservesAndExplicitlyClearsIntrinsicExecution()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Lifts", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Bench Press", category.Id, "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var chest = movement.AddExecutionPosition("Chest", MovementPositionType.Intermediate, true, false);
        var lockout = movement.AddExecutionPosition("Lockout", MovementPositionType.Start | MovementPositionType.End, true, false);
        database.Db.AddRange(category, movement);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var users = new ExecutionUserService();
        using var services = new ServiceCollection()
            .AddSingleton<IExerciseRepository>(new ExerciseRepository(database.Db))
            .AddSingleton<IMovementRepository>(new MovementRepository(database.Db))
            .AddSingleton<ICurrentUserService>(users)
            .AddPRLabApplication()
            .BuildServiceProvider();
        var controller = new ExerciseController(services.GetRequiredService<ISender>());
        var execution = new RepExecutionDetailsDTO
        {
            Eccentric = new(null, 3),
            Concentric = new(RepPhaseExecutionIntent.Explosive, null),
            PositionExecutions =
            [
                new(chest.Id, RepPositionExecutionIntent.Pause, 2),
                new(lockout.Id, RepPositionExecutionIntent.Pause, 1)
            ]
        };
        var step = new ExerciseStepPostDTO
        {
            MovementId = movement.Id,
            Sequence = 1,
            Target = new() { Value = 5, TargetType = WorkTargetType.Repetitions },
            ExecutionDetails = execution
        };
        var post = new ExercisePostDTO { Name = "Tempo bench", Steps = [step], Visibility = VisibilityScope.Private };
        Assert.IsType<UnauthorizedResult>((await controller.CreateExercise(post)).Result);
        users.User = User.Admin();
        foreach (var invalid in new[]
        {
            new RepPositionExecutionDetailsDTO(MovementExecutionPositionId.New(), RepPositionExecutionIntent.Pause, 1),
            new RepPositionExecutionDetailsDTO(chest.Id, RepPositionExecutionIntent.IsometricHold, 1)
        })
        {
            Assert.IsType<BadRequestObjectResult>((await controller.CreateExercise(post with
            {
                Steps = [step with { ExecutionDetails = execution with { PositionExecutions = [invalid] } }]
            })).Result);
        }

        var created = Assert.IsType<ExerciseGetDTO>(
            Assert.IsType<CreatedAtActionResult>((await controller.CreateExercise(post)).Result).Value);
        var createdStep = Assert.Single(created.Blocks);
        var options = ApiTestJson.Options;
        var omitted = JsonSerializer.Deserialize<ExerciseStepPutDTO>(JsonSerializer.Serialize(new
        {
            id = createdStep.Id,
            movementId = movement.Id.Value,
            sequence = 1,
            target = new { value = 5, targetType = WorkTargetType.Repetitions }
        }, options), options)!;
        Assert.False(omitted.WasExecutionDetailsProvided);
        database.Db.ChangeTracker.Clear();
        var loaded = Assert.IsType<ExerciseGetDTO>(
            Assert.IsType<OkObjectResult>((await controller.GetExercise(created.Id)).Result).Value);
        Assert.Equal(2, Assert.Single(loaded.Blocks).ExecutionDetails.PositionExecutions.Count);

        var put = new ExercisePutDTO { Name = post.Name, Blocks = [omitted] };
        var preserved = Assert.IsType<ExerciseGetDTO>(
            Assert.IsType<OkObjectResult>((await controller.UpdateExercise(created.Id, put)).Result).Value);
        Assert.Equal(2, Assert.Single(preserved.Blocks).ExecutionDetails.PositionExecutions.Count);
        database.Db.ChangeTracker.Clear();
        var clear = put with { Blocks = [omitted with { ExecutionDetails = null }] };
        var cleared = Assert.IsType<ExerciseGetDTO>(
            Assert.IsType<OkObjectResult>((await controller.UpdateExercise(created.Id, clear)).Result).Value);
        Assert.Equal(createdStep.Id, Assert.Single(cleared.Blocks).Id);
        Assert.Empty(Assert.Single(cleared.Blocks).ExecutionDetails.PositionExecutions);
    }

    private sealed class ExecutionUserService : ICurrentUserService
    {
        public User? User { get; set; }
        public bool IsAuthenticated => User is not null;
        public UserId GetRequiredUserId() => User!.Id;
        public Task<User?> GetCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(User);
        public Task<User> GetRequiredCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(User!);
    }
}
