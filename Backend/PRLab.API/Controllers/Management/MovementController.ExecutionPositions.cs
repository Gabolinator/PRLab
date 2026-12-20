using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Movement.Relation;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using PRLab.Application.Features.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;

namespace PRLab.API.Controllers.Management;

public sealed partial class MovementController
{
    [HttpGet("{id:guid}/execution-positions")]
    public async Task<ActionResult<IReadOnlyList<MovementExecutionPositionGetDTO>>> GetExecutionPositions(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new ListMovementExecutionPositionsQuery(IdentifierMapper.ToMovementId(id)), ct);
        return result.TryGetValue(out var positions)
            ? Ok(positions.Select(MovementExecutionPositionMapper.ToGetDTO).ToArray())
            : this.ToHttpFailure(result);
    }

    [HttpGet("{id:guid}/execution-positions/{positionId:guid}")]
    public async Task<ActionResult<MovementExecutionPositionGetDTO>> GetExecutionPosition(Guid id, Guid positionId, CancellationToken ct = default)
    {
        var result = await sender.Send(new GetMovementExecutionPositionQuery(IdentifierMapper.ToMovementId(id),
            IdentifierMapper.ToMovementExecutionPositionId(positionId)), ct);
        return result.TryGetValue(out var position) ? Ok(MovementExecutionPositionMapper.ToGetDTO(position)) : this.ToHttpFailure(result);
    }

    [HttpPost("{id:guid}/execution-positions")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MovementExecutionPositionGetDTO>> CreateExecutionPosition(
        Guid id, MovementExecutionPositionWriteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(new CreateMovementExecutionPositionCommand(IdentifierMapper.ToMovementId(id),
            MovementCommandMapper.ToPositionInput(payload)), ct);
        return result.TryGetValue(out var position)
            ? CreatedAtAction(nameof(GetExecutionPosition), new { id, positionId = position.Id.Value }, MovementExecutionPositionMapper.ToGetDTO(position))
            : this.ToHttpFailure(result);
    }

    [HttpPut("{id:guid}/execution-positions/{positionId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.UpdateWithCurrentUser))]
    public async Task<ActionResult<MovementExecutionPositionGetDTO>> UpdateExecutionPosition(
        Guid id, Guid positionId, MovementExecutionPositionWriteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(new UpdateMovementExecutionPositionCommand(IdentifierMapper.ToMovementId(id),
            IdentifierMapper.ToMovementExecutionPositionId(positionId), MovementCommandMapper.ToPositionInput(payload)), ct);
        return result.TryGetValue(out var position) ? Ok(MovementExecutionPositionMapper.ToGetDTO(position)) : this.ToHttpFailure(result);
    }

    [HttpDelete("{id:guid}/execution-positions/{positionId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> DeleteExecutionPosition(Guid id, Guid positionId, CancellationToken ct = default)
    {
        var result = await sender.Send(new DeleteMovementExecutionPositionCommand(IdentifierMapper.ToMovementId(id),
            IdentifierMapper.ToMovementExecutionPositionId(positionId)), ct);
        return result.TryGetValue(out _) ? NoContent() : this.ToHttpFailure(result);
    }

    [HttpPut("{id:guid}/default-pause-position")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public Task<ActionResult> SetDefaultPausePosition(Guid id, MovementDefaultPausePositionPutDTO payload, CancellationToken ct = default) =>
        SetDefaultExecutionPosition(id, RepPositionExecutionIntent.Pause, new MovementDefaultExecutionPositionPutDTO { PositionId = payload.PositionId }, ct);

    [HttpDelete("{id:guid}/default-pause-position")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public Task<ActionResult> ClearDefaultPausePosition(Guid id, CancellationToken ct = default) =>
        ClearDefaultExecutionPosition(id, RepPositionExecutionIntent.Pause, ct);

    [HttpGet("{id:guid}/default-execution-positions")]
    public async Task<ActionResult<IReadOnlyList<MovementDefaultExecutionPositionGetDTO>>> GetDefaultExecutionPositions(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new ListMovementDefaultExecutionPositionsQuery(IdentifierMapper.ToMovementId(id)), ct);
        return result.TryGetValue(out var positions) ? Ok(positions.Select(MovementExecutionPositionMapper.MapDefaultPosition).ToArray()) : this.ToHttpFailure(result);
    }

    [HttpPut("{id:guid}/default-execution-positions/{intent}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> SetDefaultExecutionPosition(
        Guid id, RepPositionExecutionIntent intent, MovementDefaultExecutionPositionPutDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(new SetMovementDefaultExecutionPositionCommand(IdentifierMapper.ToMovementId(id), intent,
            IdentifierMapper.ToMovementExecutionPositionId(payload.PositionId)), ct);
        return result.TryGetValue(out _) ? NoContent() : this.ToHttpFailure(result);
    }

    [HttpDelete("{id:guid}/default-execution-positions/{intent}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> ClearDefaultExecutionPosition(Guid id, RepPositionExecutionIntent intent, CancellationToken ct = default)
    {
        var result = await sender.Send(new ClearMovementDefaultExecutionPositionCommand(IdentifierMapper.ToMovementId(id), intent), ct);
        return result.TryGetValue(out _) ? NoContent() : this.ToHttpFailure(result);
    }
}
