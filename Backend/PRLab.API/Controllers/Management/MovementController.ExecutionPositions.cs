using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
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
    public async Task<ActionResult<IReadOnlyList<MovementExecutionPositionGetDTO>>> GetExecutionPositions(Guid id, CancellationToken ct = default) =>
        await ReadExecutionPositions(id, movement => Ok(movement.ExecutionPositions
            .OrderBy(position => position.NameKey, StringComparer.Ordinal)
            .Select(MovementExecutionPositionMapper.ToGetDTO)
            .ToArray()), ct);

    [HttpGet("{id:guid}/execution-positions/{positionId:guid}")]
    public async Task<ActionResult<MovementExecutionPositionGetDTO>> GetExecutionPosition(Guid id, Guid positionId, CancellationToken ct = default) =>
        positionId == Guid.Empty
            ? BadRequest("Position id cannot be empty.")
            : await ReadExecutionPositions(id, movement =>
                movement.GetExecutionPosition(IdentifierMapper.ToMovementExecutionPositionId(positionId)) is { } position
                    ? Ok(MovementExecutionPositionMapper.ToGetDTO(position))
                    : NotFound(), ct);

    [HttpPost("{id:guid}/execution-positions")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MovementExecutionPositionGetDTO>> CreateExecutionPosition(
        Guid id, MovementExecutionPositionWriteDTO payload, CancellationToken ct = default) =>
        await WriteExecutionPositions(id, (movement, user) =>
        {
            var position = MovementExecutionPositionMapper.Add(movement, payload, user);
            return CreatedAtAction(nameof(GetExecutionPosition),
                new { id, positionId = position.Id.Value }, MovementExecutionPositionMapper.ToGetDTO(position));
        }, ct);

    [HttpPut("{id:guid}/execution-positions/{positionId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MovementExecutionPositionGetDTO>> UpdateExecutionPosition(
        Guid id, Guid positionId, MovementExecutionPositionWriteDTO payload, CancellationToken ct = default) =>
        await WriteExecutionPosition(id, positionId, (movement, position, user) =>
        {
            MovementExecutionPositionMapper.Update(movement, position.Id, payload, user);
            return Ok(MovementExecutionPositionMapper.ToGetDTO(position));
        }, ct);

    [HttpDelete("{id:guid}/execution-positions/{positionId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public Task<ActionResult> DeleteExecutionPosition(Guid id, Guid positionId, CancellationToken ct = default) =>
        WriteExecutionPosition(id, positionId, (movement, position, user) =>
        {
            movement.RemoveExecutionPosition(position.Id, user);
            return NoContent();
        }, ct);

    [HttpPut("{id:guid}/default-pause-position")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public Task<ActionResult> SetDefaultPausePosition(
        Guid id, MovementDefaultPausePositionPutDTO payload, CancellationToken ct = default) =>
        SetDefaultPosition(id, RepPositionExecutionIntent.Pause, IdentifierMapper.ToMovementExecutionPositionId(payload.PositionId), ct);

    [HttpDelete("{id:guid}/default-pause-position")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public Task<ActionResult> ClearDefaultPausePosition(Guid id, CancellationToken ct = default) =>
        ClearDefaultExecutionPosition(id, RepPositionExecutionIntent.Pause, ct);

    [HttpGet("{id:guid}/default-execution-positions")]
    public async Task<ActionResult<IReadOnlyList<MovementDefaultExecutionPositionGetDTO>>> GetDefaultExecutionPositions(Guid id, CancellationToken ct = default) =>
        await ReadExecutionPositions(id, movement => Ok(MovementExecutionPositionMapper.ToDefaultPositionDTOs(movement)), ct);

    [HttpPut("{id:guid}/default-execution-positions/{intent}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public Task<ActionResult> SetDefaultExecutionPosition(
        Guid id,
        RepPositionExecutionIntent intent,
        MovementDefaultExecutionPositionPutDTO payload,
        CancellationToken ct = default) =>
        SetDefaultPosition(id, intent, IdentifierMapper.ToMovementExecutionPositionId(payload.PositionId), ct);

    [HttpDelete("{id:guid}/default-execution-positions/{intent}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public Task<ActionResult> ClearDefaultExecutionPosition(
        Guid id, RepPositionExecutionIntent intent, CancellationToken ct = default) =>
        WriteExecutionPositions(id, (movement, user) =>
        {
            movement.ClearDefaultExecutionPosition(intent, user);
            return NoContent();
        }, ct);

    private Task<ActionResult> SetDefaultPosition(
        Guid id, RepPositionExecutionIntent intent, MovementExecutionPositionId positionId, CancellationToken ct) =>
        WriteExecutionPositions(id, (movement, user) =>
        {
            movement.SetDefaultExecutionPosition(intent, positionId, user);
            return NoContent();
        }, ct);

    private async Task<ActionResult> ReadExecutionPositions(
        Guid id, Func<Movement, ActionResult> read, CancellationToken ct)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        var movement = await repo.GetByIdAsync(IdentifierMapper.ToMovementId(id), ct);
        return movement is null ? NotFound() : read(movement);
    }

    private Task<ActionResult> WriteExecutionPosition(
        Guid id,
        Guid positionId,
        Func<Movement, MovementExecutionPosition, User, ActionResult> write,
        CancellationToken ct)
    {
        if (positionId == Guid.Empty)
        {
            return Task.FromResult<ActionResult>(BadRequest("Position id cannot be empty."));
        }

        return WriteExecutionPositions(id, (movement, user) =>
            movement.GetExecutionPosition(IdentifierMapper.ToMovementExecutionPositionId(positionId)) is { } position
                ? write(movement, position, user)
                : NotFound(), ct);
    }

    private async Task<ActionResult> WriteExecutionPositions(
        Guid id, Func<Movement, User, ActionResult> write, CancellationToken ct)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        var user = await userService.GetCurrentUserAsync(ct);
        if (user is null)
        {
            return Unauthorized();
        }

        var movement = await repo.GetTrackedByIdAsync(IdentifierMapper.ToMovementId(id), ct);
        if (movement is null)
        {
            return NotFound();
        }

        if (user.Role != UserRole.Admin && !movement.Ownership.IsOwnedBy(user))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        ActionResult result;
        try
        {
            result = write(movement, user);
        }
        catch (ArgumentException)
        {
            return BadRequest("The request contains invalid values.");
        }
        catch (InvalidOperationException)
        {
            return Conflict("The operation conflicts with the current resource state.");
        }

        if (result is not NotFoundResult)
        {
            try
            {
                await repo.UpdateAsync(movement, ct);
            }
            catch (InvalidOperationException)
            {
                return Conflict("The operation conflicts with the current resource state.");
            }
        }

        return result;
    }

}
