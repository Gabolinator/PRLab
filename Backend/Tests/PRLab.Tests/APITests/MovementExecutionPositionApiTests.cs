using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.Controllers.Management;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.API.Mapper.Management;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Common.Logging;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.APITests;

public sealed class MovementExecutionPositionApiTests
{
    [Fact]
    public async Task CreatesReadsUpdatesAndRemovesPositionsUnderTheirOwningMovement()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        database.Db.Add(category);
        await database.Db.SaveChangesAsync();
        var owner = User.Existing(UserId.New(), "Owner", UserRole.User);
        var users = new PositionTestUserService { CurrentUser = owner };
        var controller = new MovementController(new MovementRepository(database.Db), users, new PRLabLogger());
        var payload = new MovementPostDTO
        {
            Name = "Squat",
            MovementCategoryId = category.Id,
            DefaultWorkTargetType = WorkTargetType.Repetitions,
            Visibility = VisibilityScope.Private,
            DefaultPausePositionName = " bottom ",
            ExecutionPositions =
            [
                new()
                {
                    Name = "Bottom",
                    PositionType = MovementPositionType.Intermediate,
                    SupportsPause = true,
                    SupportsIsometricHold = false
                }
            ]
        };
        var movement = Assert.IsType<MovementGetDTO>(
            Assert.IsType<CreatedAtActionResult>(await controller.CreateMovement(payload)).Value);
        var other = Assert.IsType<MovementGetDTO>(Assert.IsType<CreatedAtActionResult>(
            await controller.CreateMovement(payload with { Name = "Other", ExecutionPositions = [], DefaultPausePositionName = null })).Value);
        Assert.Empty(other.ExecutionPositions);
        Assert.Null(other.DefaultPausePositionId);

        var id = movement.Id.Value;
        var bottom = Assert.Single(movement.ExecutionPositions);
        Assert.Equal(bottom.Id, movement.DefaultPausePositionId);
        var full = Assert.IsType<MovementGetDTO>(Assert.IsType<OkObjectResult>(await controller.GetMovement(id)).Value);
        Assert.True(full.SupportsPause);
        Assert.False(full.SupportsIsometricHold);
        Assert.Equal(bottom, Assert.IsType<MovementExecutionPositionGetDTO>(
            Assert.IsType<OkObjectResult>(await controller.GetExecutionPosition(id, bottom.Id.Value)).Value));
        Assert.Single(Assert.IsType<MovementExecutionPositionGetDTO[]>(
            Assert.IsType<OkObjectResult>(await controller.GetExecutionPositions(id)).Value));
        Assert.IsType<NotFoundResult>(await controller.GetExecutionPosition(other.Id.Value, bottom.Id.Value));
        Assert.IsType<NotFoundResult>(await controller.DeleteExecutionPosition(other.Id.Value, bottom.Id.Value));
        Assert.IsType<BadRequestObjectResult>(await controller.SetDefaultPausePosition(other.Id.Value, new() { PositionId = bottom.Id }));
        Assert.IsType<ConflictObjectResult>(await controller.DeleteExecutionPosition(id, bottom.Id.Value));

        var standingPayload = new MovementExecutionPositionWriteDTO
        {
            Name = "Standing",
            PositionType = MovementPositionType.Start | MovementPositionType.End,
            SupportsPause = false,
            SupportsIsometricHold = true
        };
        users.CurrentUser = null;
        Assert.IsType<UnauthorizedResult>(await controller.CreateExecutionPosition(id, standingPayload));
        users.CurrentUser = User.Existing(UserId.New(), "Other user", UserRole.User);
        Assert.Equal(403, Assert.IsType<StatusCodeResult>(await controller.CreateExecutionPosition(id, standingPayload)).StatusCode);
        users.CurrentUser = owner;
        var standing = Assert.IsType<MovementExecutionPositionGetDTO>(
            Assert.IsType<CreatedAtActionResult>(await controller.CreateExecutionPosition(id, standingPayload)).Value);
        Assert.IsType<BadRequestObjectResult>(await controller.SetDefaultPausePosition(id, new() { PositionId = standing.Id }));
        var updated = Assert.IsType<MovementExecutionPositionGetDTO>(Assert.IsType<OkObjectResult>(
            await controller.UpdateExecutionPosition(id, standing.Id.Value,
                standingPayload with { Name = "Standing lockout", SupportsPause = true })).Value);
        Assert.Equal(standing.Id, updated.Id);
        Assert.IsType<NoContentResult>(await controller.SetDefaultPausePosition(id, new() { PositionId = standing.Id }));
        Assert.IsType<NoContentResult>(await controller.SetDefaultExecutionPosition(
            id, RepPositionExecutionIntent.IsometricHold, new() { PositionId = standing.Id }));
        var defaults = Assert.IsType<MovementDefaultExecutionPositionGetDTO[]>(
            Assert.IsType<OkObjectResult>(await controller.GetDefaultExecutionPositions(id)).Value);
        Assert.Equal(new[]
        {
            new MovementDefaultExecutionPositionGetDTO(RepPositionExecutionIntent.Pause, standing.Id),
            new MovementDefaultExecutionPositionGetDTO(RepPositionExecutionIntent.IsometricHold, standing.Id)
        }, defaults);

        var parentUpdate = new MovementPutDTO
        {
            Name = "Squat renamed",
            MovementCategoryId = category.Id,
            DefaultWorkTargetType = WorkTargetType.Repetitions
        };
        var renamed = Assert.IsType<MovementGetDTO>(
            Assert.IsType<OkObjectResult>(await controller.UpdateMovement(id, parentUpdate)).Value);
        Assert.Equal(standing.Id, renamed.DefaultPausePositionId);
        Assert.Equal(2, renamed.ExecutionPositions.Count);
        Assert.IsType<NoContentResult>(await controller.ClearDefaultPausePosition(id));
        Assert.IsType<ConflictObjectResult>(await controller.DeleteExecutionPosition(id, standing.Id.Value));
        Assert.IsType<NoContentResult>(await controller.ClearDefaultExecutionPosition(id, RepPositionExecutionIntent.IsometricHold));
        Assert.IsType<NoContentResult>(await controller.DeleteExecutionPosition(id, standing.Id.Value));
        var cleared = Assert.IsType<MovementGetDTO>(Assert.IsType<OkObjectResult>(await controller.GetMovement(id)).Value);
        Assert.Null(cleared.DefaultPausePositionId);
        Assert.Equal(bottom.Id, Assert.Single(cleared.ExecutionPositions).Id);
    }

    [Fact]
    public void SerializesPositionIdentifiersAndKeepsMovementSummariesLightweight()
    {
        var movement = Movement.NewBuiltIn("Squat", MovementCategoryId.New(), "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var position = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        movement.SetDefaultPausePosition(position.Id);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var serialized = JsonSerializer.Serialize(MovementMapper.ToGetDTO(movement), options);
        var dto = JsonSerializer.Deserialize<MovementGetDTO>(serialized, options)!;
        Assert.Equal(position.Id, dto.DefaultPausePositionId);
        Assert.Equal(position.Id, Assert.Single(dto.ExecutionPositions).Id);
        Assert.DoesNotContain("executionPositions", JsonSerializer.Serialize(MovementMapper.ToSummaryDTO(movement), options));
    }

    private sealed class PositionTestUserService : ICurrentUserService
    {
        public User? CurrentUser { get; set; }
        public bool IsAuthenticated => CurrentUser is not null;
        public UserId GetRequiredUserId() => CurrentUser!.Id;
        public Task<User?> GetCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(CurrentUser);
        public Task<User> GetRequiredCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(CurrentUser!);
    }
}
