using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.API.Mapper.Management;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.Controllers.Management;

public sealed partial class MovementController
{
    [HttpGet("{id:guid}/execution-positions")]
    public Task<IActionResult> GetExecutionPositions(Guid id, CancellationToken ct = default) =>
        ReadExecutionPositions(id, movement => Ok(movement.ExecutionPositions
            .OrderBy(position => position.NameKey, StringComparer.Ordinal)
            .Select(MovementExecutionPositionMapper.ToGetDTO)
            .ToArray()), ct);

    [HttpGet("{id:guid}/execution-positions/{positionId:guid}")]
    public Task<IActionResult> GetExecutionPosition(Guid id, Guid positionId, CancellationToken ct = default) =>
        positionId == Guid.Empty
            ? Task.FromResult<IActionResult>(BadRequest("Position id cannot be empty."))
            : ReadExecutionPositions(id, movement =>
                movement.GetExecutionPosition(MovementExecutionPositionId.FromGuid(positionId)) is { } position
                    ? Ok(MovementExecutionPositionMapper.ToGetDTO(position))
                    : NotFound(), ct);

    [HttpPost("{id:guid}/execution-positions")]
    public Task<IActionResult> CreateExecutionPosition(
        Guid id, MovementExecutionPositionWriteDTO payload, CancellationToken ct = default) =>
        WriteExecutionPositions(id, (movement, user) =>
        {
            var position = MovementExecutionPositionMapper.Add(movement, payload, user);
            return CreatedAtAction(nameof(GetExecutionPosition),
                new { id, positionId = position.Id.Value }, MovementExecutionPositionMapper.ToGetDTO(position));
        }, ct);

    [HttpPut("{id:guid}/execution-positions/{positionId:guid}")]
    public Task<IActionResult> UpdateExecutionPosition(
        Guid id, Guid positionId, MovementExecutionPositionWriteDTO payload, CancellationToken ct = default) =>
        WriteExecutionPosition(id, positionId, (movement, position, user) =>
        {
            MovementExecutionPositionMapper.Update(movement, position.Id, payload, user);
            return Ok(MovementExecutionPositionMapper.ToGetDTO(position));
        }, ct);

    [HttpDelete("{id:guid}/execution-positions/{positionId:guid}")]
    public Task<IActionResult> DeleteExecutionPosition(Guid id, Guid positionId, CancellationToken ct = default) =>
        WriteExecutionPosition(id, positionId, (movement, position, user) =>
        {
            movement.RemoveExecutionPosition(position.Id, user);
            return NoContent();
        }, ct);

    [HttpPut("{id:guid}/default-pause-position")]
    public Task<IActionResult> SetDefaultPausePosition(
        Guid id, MovementDefaultPausePositionPutDTO payload, CancellationToken ct = default) =>
        SetDefaultPosition(id, RepPositionExecutionIntent.Pause, payload.PositionId, ct);

    [HttpDelete("{id:guid}/default-pause-position")]
    public Task<IActionResult> ClearDefaultPausePosition(Guid id, CancellationToken ct = default) =>
        ClearDefaultExecutionPosition(id, RepPositionExecutionIntent.Pause, ct);

    [HttpGet("{id:guid}/default-execution-positions")]
    public Task<IActionResult> GetDefaultExecutionPositions(Guid id, CancellationToken ct = default) =>
        ReadExecutionPositions(id, movement => Ok(MovementExecutionPositionMapper.ToDefaultPositionDTOs(movement)), ct);

    [HttpPut("{id:guid}/default-execution-positions/{intent}")]
    public Task<IActionResult> SetDefaultExecutionPosition(
        Guid id,
        RepPositionExecutionIntent intent,
        MovementDefaultExecutionPositionPutDTO payload,
        CancellationToken ct = default) =>
        SetDefaultPosition(id, intent, payload.PositionId, ct);

    [HttpDelete("{id:guid}/default-execution-positions/{intent}")]
    public Task<IActionResult> ClearDefaultExecutionPosition(
        Guid id, RepPositionExecutionIntent intent, CancellationToken ct = default) =>
        WriteExecutionPositions(id, (movement, user) =>
        {
            movement.ClearDefaultExecutionPosition(intent, user);
            return NoContent();
        }, ct);

    private Task<IActionResult> SetDefaultPosition(
        Guid id, RepPositionExecutionIntent intent, MovementExecutionPositionId positionId, CancellationToken ct) =>
        WriteExecutionPositions(id, (movement, user) =>
        {
            movement.SetDefaultExecutionPosition(intent, positionId, user);
            return NoContent();
        }, ct);

    private async Task<IActionResult> ReadExecutionPositions(
        Guid id, Func<Movement, IActionResult> read, CancellationToken ct)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        try
        {
            var movement = await repo.GetByIdAsync(MovementId.FromGuid(id), ct);
            return movement is null ? NotFound() : read(movement);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return ExecutionPositionFailure(id, exception);
        }
    }

    private Task<IActionResult> WriteExecutionPosition(
        Guid id,
        Guid positionId,
        Func<Movement, MovementExecutionPosition, User, IActionResult> write,
        CancellationToken ct)
    {
        if (positionId == Guid.Empty)
        {
            return Task.FromResult<IActionResult>(BadRequest("Position id cannot be empty."));
        }

        return WriteExecutionPositions(id, (movement, user) =>
            movement.GetExecutionPosition(MovementExecutionPositionId.FromGuid(positionId)) is { } position
                ? write(movement, position, user)
                : NotFound(), ct);
    }

    private async Task<IActionResult> WriteExecutionPositions(
        Guid id, Func<Movement, User, IActionResult> write, CancellationToken ct)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        try
        {
            var user = await userService.GetCurrentUserAsync(ct);
            if (user is null)
            {
                return Unauthorized();
            }

            var movement = await repo.GetTrackedByIdAsync(MovementId.FromGuid(id), ct);
            if (movement is null)
            {
                return NotFound();
            }

            if (user.Role != UserRole.Admin && !movement.Ownership.IsOwnedBy(user))
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            IActionResult result;
            try
            {
                result = write(movement, user);
            }
            catch (ArgumentException exception)
            {
                return BadRequest(exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(exception.Message);
            }

            if (result is not NotFoundResult)
            {
                try
                {
                    await repo.UpdateAsync(movement, ct);
                }
                catch (InvalidOperationException exception)
                {
                    return Conflict(exception.Message);
                }
            }

            return result;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return ExecutionPositionFailure(id, exception);
        }
    }

    private IActionResult ExecutionPositionFailure(Guid id, Exception exception)
    {
        logger.Log(nameof(MovementController), $"Failed to process execution positions for movement {id}: {exception.Message}");
        return StatusCode(StatusCodes.Status500InternalServerError,
            $"An unexpected error occurred. {exception.GetBaseException().Message}");
    }
}
