using PRLab.API.DTO.Management;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Workout;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.WorkoutMappers;
using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using PRLab.Application.Features.Workout;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using WorkoutEntity = PRLab.Domain.Model.Entity.Workout;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/workouts")]
public sealed class WorkoutController(ISender sender) : ControllerBase
{
    [HttpPost("import/preview")]
    [ProducesResponseType<WorkoutImportPreviewResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutImportPreviewResultDTO>> PreviewWorkoutImport(
        [FromBody] WorkoutImportPreviewDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(WorkoutImportMapper.ToPreviewQuery(payload), ct);
        return result.TryGetValue(out var preview)
            ? Ok(WorkoutImportMapper.ToPreviewResult(preview))
            : this.ToHttpFailure(result);
    }

    [HttpPost("import/execute")]
    [ProducesResponseType<WorkoutImportBatchResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutImportBatchResultDTO>> ExecuteWorkoutImport(
        [FromBody] WorkoutImportExecuteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(WorkoutImportMapper.ToExecuteCommand(payload), ct);
        return result.TryGetValue(out var batch)
            ? Ok(WorkoutImportMapper.ToBatchResult(batch))
            : this.ToHttpFailure(result);
    }

    [HttpPost("export")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/json", "text/plain", "text/markdown")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult> ExportWorkout(
        [FromBody] EntityExportDTO payload,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new ExportWorkoutQuery(
            (payload.EntityIds ?? []).Select(IdentifierMapper.ToWorkoutId).ToArray(), payload.Format), ct);
        return this.ToEntityExportResponse(result);
    }

    [HttpPost("format")]
    [ProducesResponseType<WorkoutReviewFormattedContent>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutReviewFormattedContent>> FormatWorkoutDraft(FormatWorkoutDraftDTO request, CancellationToken ct)
    {
        try
        {
            var result = await sender.Send(new FormatWorkoutDraftQuery(WorkoutCommandMapper.ToDraft(request.Workout), request.Format), ct);
            return result.TryGetValue(out var document) ? Ok(document) : this.ToHttpFailure(result);
        }
        catch (ArgumentException exception)
        {
            return this.ToHttpFailure(Result<WorkoutReviewFormattedContent>.Failure(ApplicationError.Validation("workout", exception.Message)));
        }
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<WorkoutGetDTO>>> GetWorkouts(
        [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default)
    {
        var workouts = await sender.Send(new ListWorkoutsQuery(), ct);
        return Ok(WorkoutMapper.ToGetDTOs(workouts, language));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkoutGetDTO>> GetWorkout(
        Guid id, [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default)
    {
        if (id == Guid.Empty) return BadRequest("Workout id cannot be empty.");
        var workout = await sender.Send(new GetWorkoutQuery(IdentifierMapper.ToWorkoutId(id)), ct);
        return workout is null ? NotFound() : Ok(WorkoutMapper.ToGetDTO(workout, language));
    }

    [HttpGet("mine")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<IReadOnlyCollection<WorkoutGetDTO>>> GetMyWorkouts(
        [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default)
    {
        var result = await sender.Send(new ListMyWorkoutsQuery(), ct);
        return result.TryGetValue(out var workouts)
            ? Ok(WorkoutMapper.ToGetDTOs(workouts, language))
            : this.ToHttpFailure(result);
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<WorkoutGetDTO>> CreateWorkout(WorkoutPostDTO payload, CancellationToken ct = default)
    {
        var result = await SendMutationAsync(() => WorkoutCommandMapper.ToCreateCommand(payload), ct);
        return result.TryGetValue(out var workout)
            ? CreatedAtAction(nameof(GetWorkout), new { id = workout.Id.Value }, WorkoutMapper.ToGetDTO(workout))
            : this.ToHttpFailure(result);
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteWorkoutBlocks))]
    public async Task<ActionResult<WorkoutGetDTO>> UpdateWorkout(Guid id, WorkoutPutDTO payload, CancellationToken ct = default) =>
        ToResponse(await SendMutationAsync(() => WorkoutCommandMapper.ToUpdateCommand(IdentifierMapper.ToWorkoutId(id), payload), ct));

    [HttpDelete("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<IActionResult> DeleteWorkout(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new DeleteWorkoutCommand(IdentifierMapper.ToWorkoutId(id)), ct);
        return result.TryGetValue(out _) ? NoContent() : this.ToHttpFailure(result);
    }

    [HttpPost("{id:guid}/blocks")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteWorkoutBlocks))]
    public async Task<ActionResult<WorkoutGetDTO>> AddBlock(Guid id, WorkoutBlockAssignmentPostDTO payload,
        [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default) =>
        ToResponse(await SendMutationAsync(() => new AddWorkoutBlockCommand(IdentifierMapper.ToWorkoutId(id),
            WorkoutCommandMapper.ToAssignment(payload)), ct), language);

    [HttpDelete("{id:guid}/blocks/{assignmentId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteWorkoutBlocks))]
    public async Task<ActionResult<WorkoutGetDTO>> RemoveBlock(Guid id, Guid assignmentId,
        [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default) =>
        ToResponse(await sender.Send(new RemoveWorkoutBlockCommand(IdentifierMapper.ToWorkoutId(id),
            IdentifierMapper.ToWorkoutBlockAssignmentId(assignmentId)), ct), language);

    [HttpPut("{id:guid}/blocks/order")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteWorkoutBlocks))]
    public async Task<ActionResult<WorkoutGetDTO>> ReorderBlocks(Guid id, WorkoutBlockOrderPutDTO payload,
        [FromQuery] LocalizationHelper.Language? language = null, CancellationToken ct = default) =>
        ToResponse(await SendMutationAsync(() => new ReorderWorkoutBlocksCommand(IdentifierMapper.ToWorkoutId(id),
            WorkoutCommandMapper.ToOrder(payload)), ct), language);

    private async Task<Result<WorkoutEntity>> SendMutationAsync(Func<IRequest<Result<WorkoutEntity>>> createRequest, CancellationToken ct)
    {
        IRequest<Result<WorkoutEntity>> request;
        try
        {
            request = createRequest();
        }
        catch (ArgumentException exception)
        {
            return Result<WorkoutEntity>.Failure(ApplicationError.Validation("workout", exception.Message));
        }

        return await sender.Send(request, ct);
    }

    private ActionResult<WorkoutGetDTO> ToResponse(Result<WorkoutEntity> result, LocalizationHelper.Language? language = null) =>
        result.TryGetValue(out var workout) ? Ok(WorkoutMapper.ToGetDTO(workout, language)) : this.ToHttpFailure(result);
}
