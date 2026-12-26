using PRLab.API.DTO.Management;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using PRLab.Application.Features.Exercise;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/exercises")]
public sealed class ExerciseController(ISender sender) : ControllerBase
{
    [HttpPost("import/preview")]
    [ProducesResponseType<ExerciseImportPreviewResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<ExerciseImportPreviewResultDTO>> PreviewExerciseImport(
        [FromBody] ExerciseImportPreviewDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(ExerciseImportMapper.ToPreviewQuery(payload), ct);
        return result.TryGetValue(out var preview)
            ? Ok(ExerciseImportMapper.ToPreviewResult(preview))
            : this.ToHttpFailure(result);
    }

    [HttpPost("import/execute")]
    [ProducesResponseType<ExerciseImportBatchResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<ExerciseImportBatchResultDTO>> ExecuteExerciseImport(
        [FromBody] ExerciseImportExecuteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(ExerciseImportMapper.ToExecuteCommand(payload), ct);
        return result.TryGetValue(out var batch)
            ? Ok(ExerciseImportMapper.ToBatchResult(batch))
            : this.ToHttpFailure(result);
    }

    [HttpPost("export-seed")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult> ExportExerciseSeed(
        [FromBody] EntitySeedExportDTO payload,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new ExportExerciseSeedQuery(
            (payload.EntityIds ?? []).Select(IdentifierMapper.ToExerciseId).ToArray()), ct);
        return this.ToSeedExportResponse(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ExerciseGetDTO>> GetExercise(
        Guid id,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Exercise id cannot be empty.");
        }

        var exercise = await sender.Send(new GetExerciseQuery(IdentifierMapper.ToExerciseId(id)), ct);
        return exercise is null ? NotFound() : Ok(ExerciseMapper.ToGetDTO(exercise, language));
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<ExerciseGetDTO>>> GetAllExercises(
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        var exercises = await sender.Send(new ListExercisesQuery(), ct);
        return Ok(ExerciseMapper.ToGetDTOs(exercises, language));
    }

    [HttpGet("by-movement/{movementId:guid}")]
    [ProducesResponseType<IReadOnlyCollection<ExerciseGetDTO>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<IReadOnlyCollection<ExerciseGetDTO>>> GetExercisesByMovement(
        Guid movementId,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (movementId == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        var exercises = await sender.Send(new ListExercisesByMovementQuery(IdentifierMapper.ToMovementId(movementId)), ct);
        return Ok(ExerciseMapper.ToGetDTOs(exercises, language));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<ExerciseGetDTO>> CreateExercise(ExercisePostDTO payload, CancellationToken ct = default)
    {
        CreateExerciseCommand command;
        try
        {
            command = ExerciseCommandMapper.ToCreateCommand(payload);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(exception.Message);
        }

        var result = await sender.Send(command, ct);
        return result.TryGetValue(out var exercise)
            ? CreatedAtAction(nameof(GetExercise), new { id = exercise.Id.Value }, ExerciseMapper.ToGetDTO(exercise))
            : this.ToHttpFailure(result);
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Update))]
    public async Task<ActionResult<ExerciseGetDTO>> UpdateExercise(Guid id, ExercisePutDTO payload, CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Exercise id cannot be empty.");
        }

        UpdateExerciseCommand command;
        try
        {
            command = new UpdateExerciseCommand(IdentifierMapper.ToExerciseId(id), ExerciseUpdateMapper.ToUpdate(payload));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(exception.Message);
        }

        var result = await sender.Send(command, ct);
        return result.TryGetValue(out var exercise) ? Ok(ExerciseMapper.ToGetDTO(exercise)) : this.ToHttpFailure(result);
    }

    [HttpDelete("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> DeleteExercise(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new DeleteExerciseCommand(IdentifierMapper.ToExerciseId(id)), ct);
        return result.TryGetValue(out _) ? NoContent() : this.ToHttpFailure(result);
    }
}
