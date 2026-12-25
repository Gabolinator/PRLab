using MediatR;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using PRLab.Application.Features.Equipment;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/equipment")]
public sealed class EquipmentManagementController(ISender sender) : ControllerBase
{
    [HttpPost("import/preview")]
    [ProducesResponseType<EquipmentImportPreviewResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<EquipmentImportPreviewResultDTO>> PreviewEquipmentImport(
        [FromBody] EquipmentImportPreviewDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(EquipmentImportMapper.ToPreviewQuery(payload), ct);
        return result.TryGetValue(out var preview)
            ? Ok(EquipmentImportMapper.ToPreviewResult(preview))
            : this.ToHttpFailure(result);
    }

    [HttpPost("import/execute")]
    [ProducesResponseType<EquipmentImportBatchResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<EquipmentImportBatchResultDTO>> ExecuteEquipmentImport(
        [FromBody] EquipmentImportExecuteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(EquipmentImportMapper.ToExecuteCommand(payload), ct);
        return result.TryGetValue(out var batch)
            ? Ok(EquipmentImportMapper.ToBatchResult(batch))
            : this.ToHttpFailure(result);
    }

    [HttpPost("export-seed")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult> ExportEquipmentSeed(
        [FromBody] EquipmentSeedExportDTO payload,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new ExportEquipmentSeedQuery(
            (payload.EquipmentIds ?? []).Select(IdentifierMapper.ToEquipmentId).ToArray()), ct);
        return this.ToSeedExportResponse(result);
    }

    [HttpDelete("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> DeleteEquipment(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new DeleteEquipmentCommand(IdentifierMapper.ToEquipmentId(id)), ct);
        return result.Success ? NoContent() : this.ToHttpFailure(result);
    }
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EquipmentGetDTO>> GetEquipment(Guid id, CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Equipment id cannot be empty.");
        }

        var equipment = await sender.Send(new GetEquipmentQuery(IdentifierMapper.ToEquipmentId(id)), ct);
        if (equipment is null)
        {
            return NotFound();
        }

        return Ok(EquipmentMapper.ToGetDTO(equipment));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<EquipmentGetDTO>>> GetAllEquipments(CancellationToken ct = default)
    {
        var equipments = await sender.Send(new ListEquipmentQuery(), ct);
        return Ok(EquipmentMapper.ToGetDTOs(equipments));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<EquipmentGetDTO>> PostEquipment(
        [FromBody] EquipmentPostDTO? payload,
        CancellationToken ct = default)
    {
        if (payload is null)
        {
            return BadRequest("Payload cannot be null.");
        }

        var result = await sender.Send(EquipmentMapper.ToCreateCommand(payload), ct);
        if (!result.TryGetValue(out var equipment))
        {
            return this.ToHttpFailure(result);
        }

        var response = EquipmentMapper.ToGetDTO(equipment);
        return CreatedAtAction(nameof(GetEquipment), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Update))]
    public async Task<ActionResult<EquipmentGetDTO>> PutEquipment(
        Guid id,
        [FromBody] EquipmentPutDTO? payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Equipment id cannot be empty.");
        }

        if (payload is null)
        {
            return BadRequest("Payload cannot be null.");
        }

        var command = EquipmentUpdateMapper.ToUpdateCommand(IdentifierMapper.ToEquipmentId(id), payload);
        var result = await sender.Send(command, ct);
        if (!result.TryGetValue(out var equipment))
        {
            return this.ToHttpFailure(result);
        }

        return Ok(EquipmentMapper.ToGetDTO(equipment));
    }
}
