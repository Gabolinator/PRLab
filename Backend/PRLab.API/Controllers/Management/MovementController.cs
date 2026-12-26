using PRLab.API.DTO.Management;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using PRLab.Application.Features.Movement;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/movements")]
public sealed partial class MovementController : ControllerBase
{
    private readonly ISender sender;

    public MovementController(ISender sender)
    {
        this.sender = sender;
    }

    [HttpPost("import/preview")]
    [ProducesResponseType<MovementImportPreviewResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MovementImportPreviewResultDTO>> PreviewMovementImport(
        [FromBody] MovementImportPreviewDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MovementImportMapper.ToPreviewQuery(payload), ct);
        return result.TryGetValue(out var preview)
            ? Ok(MovementImportMapper.ToPreviewResult(preview))
            : this.ToHttpFailure(result);
    }

    [HttpPost("import/execute")]
    [ProducesResponseType<MovementImportBatchResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MovementImportBatchResultDTO>> ExecuteMovementImport(
        [FromBody] MovementImportExecuteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MovementImportMapper.ToExecuteCommand(payload), ct);
        return result.TryGetValue(out var batch)
            ? Ok(MovementImportMapper.ToBatchResult(batch))
            : this.ToHttpFailure(result);
    }

    [HttpPost("export-seed")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult> ExportMovementSeed(
        [FromBody] EntitySeedExportDTO payload,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new ExportMovementSeedQuery(
            (payload.EntityIds ?? []).Select(IdentifierMapper.ToMovementId).ToArray()), ct);
        return this.ToSeedExportResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MovementGetDTO>> GetMovement(
        Guid id, [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        var movement = await sender.Send(new GetMovementQuery(IdentifierMapper.ToMovementId(id)), ct);
        return movement is null ? NotFound() : Ok(MovementMapper.ToGetDTO(movement, language));
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<MovementGetDTO>>> GetAllMovements(
        [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default)
    {
        var movements = await sender.Send(new ListMovementsQuery(), ct);
        return Ok(MovementMapper.ToGetDTOs(movements, language));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<MovementGetDTO>> CreateMovement(MovementPostDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MovementCommandMapper.ToCreateCommand(payload), ct);
        return result.TryGetValue(out var movement)
            ? CreatedAtAction(nameof(GetMovement), new { id = movement.Id.Value }, MovementMapper.ToGetDTO(movement))
            : this.ToHttpFailure(result);
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Update))]
    public async Task<ActionResult<MovementGetDTO>> UpdateMovement(Guid id, MovementPutDTO payload, CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }
        var movementId = IdentifierMapper.ToMovementId(id);
        UpdateMovementCommand command;
        try
        {
            command = new UpdateMovementCommand(movementId, MovementUpdateMapper.ToUpdate(movementId, payload));
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(exception.ParamName ?? string.Empty, exception.Message);
            return ValidationProblem(ModelState);
        }
        var result = await sender.Send(command, ct);
        return result.TryGetValue(out var movement) ? Ok(MovementMapper.ToGetDTO(movement)) : this.ToHttpFailure(result);
    }

    [HttpDelete("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> DeleteMovement(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new DeleteMovementCommand(IdentifierMapper.ToMovementId(id)), ct);
        return result.TryGetValue(out _) ? NoContent() : this.ToHttpFailure(result);
    }
}
