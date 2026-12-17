using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Exercise;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/exercises")]
public sealed class ExerciseController : ControllerBase
{
    private readonly IExerciseRepository repo;
    private readonly IMovementRepository movements;
    private readonly ICurrentUserService userService;

    public ExerciseController(
        IExerciseRepository repo,
        ICurrentUserService userService,
        IMovementRepository movements)
    {
        this.repo = repo;
        this.movements = movements;
        this.userService = userService;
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

        var exercise = await repo.GetByIdAsync(IdentifierMapper.ToExerciseId(id), ct);

        if (exercise is null)
        {
            return NotFound();
        }

        return Ok(ExerciseMapper.ToGetDTO(exercise, language));
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<ExerciseGetDTO>>> GetAllExercises(
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        var exercises = await repo.ListAsync(ct);

        return Ok(ExerciseMapper.ToGetDTOs(exercises, language));
    }

    [HttpGet("by-movement/{movementId:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<ExerciseGetDTO>>> GetExercisesByMovement(
        Guid movementId,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (movementId == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        var exercises = await repo.ListByMovementAsync(
            IdentifierMapper.ToMovementId(movementId),
            ct);

        return Ok(ExerciseMapper.ToGetDTOs(exercises, language));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<ExerciseGetDTO>> CreateExercise(
        ExercisePostDTO payload,
        CancellationToken ct = default)
    {
        try
        {
            var nameExists = await repo.NameExistsAsync(
                payload.Name,
                null,
                ct);

            if (nameExists)
            {
                return Conflict("An exercise with this name already exists.");
            }

            var activeUser = await userService.GetCurrentUserAsync(ct);

            if (activeUser is null)
            {
                return Unauthorized();
            }

            var movementIds = payload.Steps
                .Where(step => step.ExecutionDetails?.PositionExecutions.Count > 0)
                .Select(step => IdentifierMapper.ToMovementId(step.MovementId))
                .Distinct()
                .ToArray();
            var executionMovements = await movements.GetExecutionMovementsAsync(movementIds, ct);
            var exercise = ExerciseMapper.ToEntity(payload, activeUser, executionMovements.GetValueOrDefault);

            var createdExercise = await repo.CreateAsync(exercise, ct);

            return CreatedAtAction(
                nameof(GetExercise),
                new { id = createdExercise.Id.Value },
                ExerciseMapper.ToGetDTO(createdExercise));
        }
        catch (ArgumentException)
        {
            return BadRequest("The request contains invalid values.");
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ExerciseGetDTO>> UpdateExercise(
        Guid id,
        ExercisePutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Exercise id cannot be empty.");
        }

        try
        {
            var exerciseId = IdentifierMapper.ToExerciseId(id);

            var exercise = await repo.GetTrackedByIdAsync(exerciseId, ct);

            if (exercise is null)
            {
                return NotFound();
            }

            var nameExists = await repo.NameExistsAsync(
                payload.Name,
                exerciseId,
                ct);

            if (nameExists)
            {
                return Conflict("Another exercise with this name already exists.");
            }

            var activeUser = await userService.GetCurrentUserAsync(ct);
            var update = ExerciseUpdateMapper.ToUpdate(exercise, payload, activeUser);

            var movementIds = (payload.Blocks ?? [])
                .Where(step => step.ExecutionDetails?.PositionExecutions.Count > 0)
                .Select(step => IdentifierMapper.ToMovementId(step.MovementId))
                .Distinct()
                .ToArray();
            var executionMovements = await movements.GetExecutionMovementsAsync(movementIds, ct);
            exercise.Update(update, executionMovements.GetValueOrDefault);

            await repo.UpdateAsync(exercise, ct);

            return Ok(ExerciseMapper.ToGetDTO(exercise));
        }
        catch (ArgumentException)
        {
            return BadRequest("The request contains invalid values.");
        }
    }
}
