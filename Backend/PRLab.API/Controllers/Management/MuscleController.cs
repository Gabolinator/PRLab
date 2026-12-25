using PRLab.API.DTO.Management;
using MediatR;
using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Muscle;
using PRLab.API.DTO.Management.Muscle.Query;
using PRLab.API.DTO.Management.Muscle.Relation;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Features.Muscle;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/muscles")]
public sealed class MuscleController(ISender sender) : ControllerBase
{
    [HttpPost("import/preview")]
    [ProducesResponseType<MuscleImportPreviewResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MuscleImportPreviewResultDTO>> PreviewMuscleImport(
        [FromBody] MuscleImportPreviewDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MuscleImportMapper.ToPreviewQuery(payload), ct);
        return result.TryGetValue(out var preview)
            ? Ok(MuscleImportMapper.ToPreviewResult(preview))
            : this.ToHttpFailure(result);
    }

    [HttpPost("import/execute")]
    [ProducesResponseType<MuscleImportBatchResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MuscleImportBatchResultDTO>> ExecuteMuscleImport(
        [FromBody] MuscleImportExecuteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MuscleImportMapper.ToExecuteCommand(payload), ct);
        return result.TryGetValue(out var batch)
            ? Ok(MuscleImportMapper.ToBatchResult(batch))
            : this.ToHttpFailure(result);
    }

    [HttpPost("export-seed")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult> ExportMuscleSeed(
        [FromBody] EntitySeedExportDTO payload,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new ExportMuscleSeedQuery(
            (payload.EntityIds ?? []).Select(IdentifierMapper.ToMuscleId).ToArray()), ct);
        return this.ToSeedExportResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MuscleGetDTO>> GetMuscle(
        Guid id,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        var muscle = await sender.Send(new GetMuscleQuery(IdentifierMapper.ToMuscleId(id)), ct);

        if (muscle is null)
        {
            return NotFound();
        }

        return Ok(MuscleMapper.ToGetDTO(muscle, language));
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<MuscleGetDTO>>> GetAllMuscles(
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        var muscles = await sender.Send(new ListMusclesQuery(), ct);

        return Ok(MuscleMapper.ToGetDTOs(muscles, language));
    }

    [HttpGet("by-functions")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<MuscleGetDTO>>> GetMusclesByFunctions(
        [FromQuery] MuscleFunctionQueryDTO query,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (!Enum.IsDefined(query.MatchMode))
        {
            return BadRequest(
                $"Unsupported function match mode '{query.MatchMode}'.");
        }

        var invalidFunction = query.Functions
            .FirstOrDefault(function => !Enum.IsDefined(function));

        if (query.Functions.Any(function => !Enum.IsDefined(function)))
        {
            return BadRequest(
                $"Unsupported muscle function '{invalidFunction}'.");
        }

        var invalidRole = query.Roles
            .FirstOrDefault(role => !Enum.IsDefined(role));

        if (query.Roles.Any(role => !Enum.IsDefined(role)))
        {
            return BadRequest(
                $"Unsupported muscle function role '{invalidRole}'.");
        }

        var distinctFunctions = query.Functions
            .Distinct()
            .ToList();

        var distinctRoles = query.Roles
            .Distinct()
            .ToList();

        var muscles = await sender.Send(new ListMusclesByFunctionsQuery(distinctFunctions, distinctRoles,
            query.MatchMode == MuscleFunctionMatchMode.All), ct);

        return Ok(
            MuscleMapper.ToGetDTOs(
                muscles,
                query.Language));
    }

    [HttpPost]
    public async Task<ActionResult<MuscleGetDTO>> CreateMuscle(
        MusclePostDTO payload,
        CancellationToken ct = default)
    {
        var result = await sender.Send(MuscleMapper.ToCreateCommand(payload), ct);
        if (!result.TryGetValue(out var muscle))
        {
            return this.ToHttpFailure(result);
        }

        return CreatedAtAction(nameof(GetMuscle), new { id = muscle.Id.Value }, MuscleMapper.ToGetDTO(muscle));
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Update))]
    public async Task<ActionResult<MuscleGetDTO>> UpdateMuscle(
        Guid id, MusclePutDTO payload, CancellationToken ct = default)
    {
        var command = new UpdateMuscleCommand(IdentifierMapper.ToMuscleId(id),
            MuscleUpdateMapper.ToUpdate(payload, null),
            payload.Functions is null ? null : MuscleMapper.ToFunctionDefinitions(payload.Functions),
            payload.AntagonistIds?.Select(IdentifierMapper.ToMuscleId).ToArray());
        return ToResponse(await sender.Send(command, ct));
    }

    [HttpDelete("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> DeleteMuscle(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new DeleteMuscleCommand(IdentifierMapper.ToMuscleId(id)), ct);
        return result.Success ? NoContent() : this.ToHttpFailure(result);
    }

    [HttpPost("{id:guid}/antagonists/{antagonistId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Get))]
    public async Task<ActionResult<MuscleGetDTO>> AddAntagonist(
        Guid id,
        Guid antagonistId,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        if (antagonistId == Guid.Empty)
        {
            return BadRequest("Antagonist muscle id cannot be empty.");
        }

        if (id == antagonistId)
        {
            return BadRequest("A muscle cannot be its own antagonist.");
        }

        var command = new AddMuscleAntagonistCommand(IdentifierMapper.ToMuscleId(id), IdentifierMapper.ToMuscleId(antagonistId));
        return ToResponse(await sender.Send(command, ct));
    }

    [HttpDelete("{id:guid}/antagonists/{antagonistId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Get))]
    public async Task<ActionResult<MuscleGetDTO>> RemoveAntagonist(
        Guid id,
        Guid antagonistId,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        if (antagonistId == Guid.Empty)
        {
            return BadRequest("Antagonist muscle id cannot be empty.");
        }

        var command = new RemoveMuscleAntagonistCommand(IdentifierMapper.ToMuscleId(id), IdentifierMapper.ToMuscleId(antagonistId));
        return ToResponse(await sender.Send(command, ct));
    }

    [HttpPut("{id:guid}/antagonists")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Get))]
    public async Task<ActionResult<MuscleGetDTO>> UpdateAntagonists(
        Guid id,
        MuscleAntagonistsPutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        if (payload.AntagonistIds.Any(antagonistId => antagonistId == Guid.Empty))
        {
            return BadRequest("Antagonist ids cannot contain empty values.");
        }

        if (payload.AntagonistIds.Any(antagonistId => antagonistId == id))
        {
            return BadRequest("A muscle cannot be its own antagonist.");
        }

        var antagonistIds = payload.AntagonistIds.Select(IdentifierMapper.ToMuscleId).Distinct().ToArray();
        return ToResponse(await sender.Send(new UpdateMuscleAntagonistsCommand(IdentifierMapper.ToMuscleId(id), antagonistIds), ct));
    }

    private ActionResult<MuscleGetDTO> ToResponse(Result<Muscle> result) =>
        result.TryGetValue(out var muscle) ? Ok(MuscleMapper.ToGetDTO(muscle)) : this.ToHttpFailure(result);
}
