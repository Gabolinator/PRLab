using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Workout;
using PRLab.API.DTO.Management.Workout.WorkoutBlock;
using PRLab.API.DTO.Management.Workout.WorkoutBlockAssignment;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.API.Mapper.Management.WorkoutMappers;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/workouts")]
public class WorkoutController : ControllerBase
{
    private readonly IWorkoutRepository repo;
    private readonly ICurrentUserService userService;
    private readonly IWorkoutBlockRepository blockRepo;

    public WorkoutController(
        IWorkoutRepository repo,
        IWorkoutBlockRepository blockRepo,
        ICurrentUserService userService)
    {
        this.repo = repo;
        this.userService = userService;
        this.blockRepo = blockRepo;
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<WorkoutGetDTO>>> GetWorkouts(
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        var workouts = await repo.ListAsync(ct);

        return Ok(WorkoutMapper.ToGetDTOs(workouts, language));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkoutGetDTO>> GetWorkout(
        Guid id,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Workout id cannot be empty.");
        }

        var workout = await repo.GetByIdAsync(IdentifierMapper.ToWorkoutId(id), ct);

        if (workout is null)
        {
            return NotFound();
        }

        return Ok(WorkoutMapper.ToGetDTO(workout, language));
    }

    [HttpGet("mine")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<IReadOnlyCollection<WorkoutGetDTO>>> GetMyWorkouts(
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        // based on account type , get workout from this user , from their coach , or other public workout

        var currentUser = await userService.GetCurrentUserAsync(ct);
        if (currentUser == null)
        {
            return StatusCode(
                StatusCodes.Status401Unauthorized,
                $"Failed to get Current User");
        }

        var userId = currentUser.Id;

        var workouts = await repo.ListByAuthorIdAsync(userId, ct);

        return Ok(WorkoutMapper.ToGetDTOs(workouts, language));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<WorkoutGetDTO>> CreateWorkout(
        WorkoutPostDTO payload,
        CancellationToken ct = default)
    {
        var nameExists = await repo.NameExistsAsync(
            payload.Name,
            null,
            ct);

        if (nameExists)
        {
            return Conflict("An Workout with this name already exists.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }

        var workout = WorkoutMapper.ToEntity(payload, activeUser);

        var createdWorkout = await repo.CreateAsync(workout, ct);

        return CreatedAtAction(
            nameof(GetWorkout),
            new { id = createdWorkout.Id.Value },
            WorkoutMapper.ToGetDTO(createdWorkout));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<WorkoutGetDTO>> UpdateWorkout(
        Guid id,
        WorkoutPutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Workout id cannot be empty.");
        }

        var workoutId = IdentifierMapper.ToWorkoutId(id);

        var workout = await repo.GetTrackedByIdAsync(workoutId, ct);

        if (workout is null)
        {
            return NotFound();
        }

        var nameExists = await repo.NameExistsAsync(
            payload.Name,
            workoutId,
            ct);

        if (nameExists)
        {
            return Conflict("Another Workout with this name already exists.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);
        var update = WorkoutUpdateMapper.ToUpdate(workout, payload, activeUser);

        workout.Update(update);

        await repo.UpdateAsync(workout, ct);

        return Ok(WorkoutMapper.ToGetDTO(workout));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<IActionResult> DeleteWorkout(
        Guid id,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Workout id cannot be empty.");
        }

        var workoutId = IdentifierMapper.ToWorkoutId(id);

        var workout = await repo.GetTrackedByIdAsync(workoutId, ct);

        if (workout is null)
        {
            return NotFound();
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }

        workout.MarkDeleted(activeUser);

        await repo.UpdateAsync(workout, ct);

        return NoContent();
    }

    [HttpPost("{id:guid}/blocks")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteWorkoutBlocks))]
    public async Task<ActionResult<WorkoutGetDTO>> AddBlock(
        Guid id,
        WorkoutBlockAssignmentPostDTO payload,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Workout id cannot be empty.");
        }

        if (payload.WorkoutBlockId == Guid.Empty)
        {
            return BadRequest("Workout block id cannot be empty.");
        }

        if (payload.Sequence.HasValue && payload.Sequence.Value < 1)
        {
            return BadRequest("Sequence must be greater than zero.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }

        var workoutId = IdentifierMapper.ToWorkoutId(id);

        var workout = await repo.GetTrackedByIdAsync(workoutId, ct);

        if (workout is null)
        {
            return NotFound();
        }

        WorkoutBlockAssignment? workoutBlockAssignment = null;
        if (payload.Block is not null)
        {
            var workoutBlock = WorkoutBlockMapper.ToEntity(payload.Block, activeUser);
            workoutBlockAssignment = WorkoutBlockMapper.ToAssignment(workoutId,  workoutBlock, payload.Sequence);
        }

        else {

            workoutBlockAssignment = await blockRepo.GetTrackedByIdAsync(
            IdentifierMapper.ToWorkoutBlockId(payload.WorkoutBlockId),
            ct);
        }

        if (workoutBlockAssignment is null)
        {
            return NotFound("Workout block was not found.");
        }

        var sequence = payload.Sequence ?? workout.Blocks.Count + 1;

        workout.AddBlock(
            workoutBlockAssignment,
            activeUser,
            sequence);

        await repo.UpdateAsync(workout, ct);

        return Ok(WorkoutMapper.ToGetDTO(workout, language));
    }

    [HttpDelete("{id:guid}/blocks/{assignmentId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteWorkoutBlocks))]
    public async Task<ActionResult<WorkoutGetDTO>> RemoveBlock(
        Guid id,
        Guid assignmentId,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Workout id cannot be empty.");
        }

        if (assignmentId == Guid.Empty)
        {
            return BadRequest("Workout block assignment id cannot be empty.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }

        var workoutId = IdentifierMapper.ToWorkoutId(id);
        var workoutBlockAssignmentId = IdentifierMapper.ToWorkoutBlockAssignmentId(assignmentId);

        var workout = await repo.GetTrackedByIdAsync(workoutId, ct);

        if (workout is null)
        {
            return NotFound();
        }

        var assignmentExists = workout.Blocks.Any(
            blockAssignment => blockAssignment.Id == workoutBlockAssignmentId);

        if (!assignmentExists)
        {
            return NotFound("Workout block assignment was not found.");
        }

        workout.RemoveBlock(
            workoutBlockAssignmentId,
            activeUser);

        await repo.UpdateAsync(workout, ct);

        return Ok(WorkoutMapper.ToGetDTO(workout, language));
    }

    [HttpPut("{id:guid}/blocks/order")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteWorkoutBlocks))]
    public async Task<ActionResult<WorkoutGetDTO>> ReorderBlocks(
        Guid id,
        WorkoutBlockOrderPutDTO payload,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Workout id cannot be empty.");
        }

        if (payload.Blocks.Count == 0)
        {
            return BadRequest("At least one block assignment is required.");
        }

        if (payload.Blocks.Any(block => block.AssignmentId == Guid.Empty))
        {
            return BadRequest("Workout block assignment id cannot be empty.");
        }

        if (payload.Blocks.Any(block => block.Sequence < 1))
        {
            return BadRequest("Sequence must be greater than zero.");
        }

        var duplicateAssignmentExists = payload.Blocks
            .GroupBy(block => block.AssignmentId)
            .Any(group => group.Count() > 1);

        if (duplicateAssignmentExists)
        {
            return BadRequest("Duplicate workout block assignment ids are not allowed.");
        }

        var duplicateSequenceExists = payload.Blocks
            .GroupBy(block => block.Sequence)
            .Any(group => group.Count() > 1);

        if (duplicateSequenceExists)
        {
            return BadRequest("Duplicate block sequences are not allowed.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }

        var workoutId = IdentifierMapper.ToWorkoutId(id);

        var workout = await repo.GetTrackedByIdAsync(workoutId, ct);

        if (workout is null)
        {
            return NotFound();
        }

        if (payload.Blocks.Count != workout.Blocks.Count)
        {
            return BadRequest("Reorder payload must include every workout block assignment.");
        }

        var existingAssignmentIds = workout.Blocks
            .Select(blockAssignment => blockAssignment.Id)
            .ToHashSet();

        var missingAssignmentExists = payload.Blocks
            .Any(block => !existingAssignmentIds.Contains(IdentifierMapper.ToWorkoutBlockAssignmentId(block.AssignmentId)));

        if (missingAssignmentExists)
        {
            return BadRequest("One or more block assignments do not belong to this workout.");
        }

        var expectedSequences = Enumerable
            .Range(1, workout.Blocks.Count)
            .ToHashSet();

        var requestedSequences = payload.Blocks
            .Select(block => block.Sequence)
            .ToHashSet();

        if (!expectedSequences.SetEquals(requestedSequences))
        {
            return BadRequest("Block sequences must be contiguous and start at 1.");
        }

        foreach (var block in payload.Blocks.OrderBy(block => block.Sequence))
        {
            workout.MoveBlock(
                IdentifierMapper.ToWorkoutBlockAssignmentId(block.AssignmentId),
                block.Sequence,
                activeUser);
        }

        await repo.UpdateAsync(workout, ct);

        return Ok(WorkoutMapper.ToGetDTO(workout, language));
    }

}
