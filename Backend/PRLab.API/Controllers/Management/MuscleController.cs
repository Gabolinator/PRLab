using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Muscle;
using PRLab.API.DTO.Management.Muscle.Query;
using PRLab.API.DTO.Management.Muscle.Relation;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using PRLab.Common.Logging;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/muscles")]
public sealed class MuscleController : ControllerBase
{
    private readonly IMuscleRepository repo;
    private readonly IAppLogger logger;
    private readonly ICurrentUserService userService;

    public MuscleController(
        IMuscleRepository repo,
        ICurrentUserService userService,
        IAppLogger logger)
    {
        this.repo = repo;
        this.logger = logger;
        this.userService = userService;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetMuscle(
        Guid id,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        try
        {
            var muscle = await repo.GetByIdAsync(MuscleId.FromGuid(id), ct);

            if (muscle is null)
            {
                return NotFound();
            }

            return Ok(MuscleMapper.ToGetDTO(muscle, language));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(MuscleController),
                $"Failed to get muscle {id}: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAllMuscles(
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        try
        {
            var muscles = await repo.ListAsync(ct);

            return Ok(MuscleMapper.ToGetDTOs(muscles, language));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(MuscleController),
                $"Failed to get muscles: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred.{exception.GetBaseException().Message}");
        }
    }

    [HttpGet("by-functions")]
public async Task<IActionResult> GetMusclesByFunctions(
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

    try
    {
        var distinctFunctions = query.Functions
            .Distinct()
            .ToList();

        var distinctRoles = query.Roles
            .Distinct()
            .ToList();

        IReadOnlyList<Muscle> muscles = query.MatchMode switch
        {
            MuscleFunctionMatchMode.Any =>
                await repo.ListByAnyFunctionsAsync(
                    distinctFunctions,
                    distinctRoles,
                    ct),

            MuscleFunctionMatchMode.All =>
                await repo.ListByAllFunctionsAsync(
                    distinctFunctions,
                    distinctRoles,
                    ct),

            _ => throw new ArgumentOutOfRangeException(
                nameof(query.MatchMode),
                query.MatchMode,
                "Unsupported function match mode.")
        };

        return Ok(
            MuscleMapper.ToGetDTOs(
                muscles,
                query.Language));
    }
    catch (Exception exception)
    {
        logger.Log(
            nameof(MuscleController),
            $"Failed to get muscles by functions: " +
            $"{exception.Message}");

        return StatusCode(
            StatusCodes.Status500InternalServerError,
            "An unexpected error occurred.");
    }
}
    
    [HttpPost]
    public async Task<IActionResult> CreateMuscle(
        MusclePostDTO payload,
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
                return Conflict("A muscle with this name already exists.");
            }

            var activeUser = await userService.GetCurrentUserAsync(ct);
            var muscle = MuscleMapper.ToEntity(payload, activeUser);

            var createdMuscle = await repo.CreateAsync(muscle, ct);

            return CreatedAtAction(
                nameof(GetMuscle),
                new { id = createdMuscle.Id.Value },
                MuscleMapper.ToGetDTO(createdMuscle));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(MuscleController),
                $"Failed to create muscle: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateMuscle(
        Guid id,
        MusclePutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        try
        {
            var muscleId = MuscleId.FromGuid(id);

            var muscle = await repo.GetTrackedByIdAsync(muscleId, ct);

            if (muscle is null)
            {
                return NotFound();
            }

            var nameExists = await repo.NameExistsAsync(
                payload.Name,
                muscleId,
                ct);

            if (nameExists)
            {
                return Conflict("Another muscle with this name already exists.");
            }

            var activeUser = await userService.GetCurrentUserAsync(ct);
            var update = MuscleUpdateMapper.ToUpdate(payload, activeUser);

            muscle.Update(update);

            await repo.UpdateAsync(muscle, ct);

            return Ok(MuscleMapper.ToGetDTO(muscle));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(MuscleController),
                $"Failed to update muscle {id}: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }

    [HttpPost("{id:guid}/antagonists/{antagonistId:guid}")]
    public async Task<IActionResult> AddAntagonist(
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

        try
        {
            var muscleId = MuscleId.FromGuid(id);
            var antagonistMuscleId = MuscleId.FromGuid(antagonistId);

            var muscle = await repo.GetByIdAsync(muscleId, ct);

            if (muscle is null)
            {
                return NotFound("Muscle was not found.");
            }

            var antagonistExists = await repo.ExistsAsync(antagonistMuscleId, ct);

            if (!antagonistExists)
            {
                return NotFound("Antagonist muscle was not found.");
            }

            muscle.AddAntagonist(antagonistMuscleId);

            await repo.UpdateAsync(muscle, ct);

            return Ok(MuscleMapper.ToGetDTO(muscle));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(MuscleController),
                $"Failed to add antagonist {antagonistId} to muscle {id}: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }

    [HttpDelete("{id:guid}/antagonists/{antagonistId:guid}")]
    public async Task<IActionResult> RemoveAntagonist(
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

        try
        {
            var muscle = await repo.GetByIdAsync(MuscleId.FromGuid(id), ct);

            if (muscle is null)
            {
                return NotFound();
            }

            muscle.RemoveAntagonist(MuscleId.FromGuid(antagonistId));

            await repo.UpdateAsync(muscle, ct);

            return Ok(MuscleMapper.ToGetDTO(muscle));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(MuscleController),
                $"Failed to remove antagonist {antagonistId} from muscle {id}: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }

    [HttpPut("{id:guid}/antagonists")]
    public async Task<IActionResult> UpdateAntagonists(
        Guid id,
        MuscleAntagonistsPutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        if (payload.AntagonistIds.Any(antagonistId => antagonistId.Value == Guid.Empty))
        {
            return BadRequest("Antagonist ids cannot contain empty values.");
        }

        if (payload.AntagonistIds.Any(antagonistId => antagonistId.Value == id))
        {
            return BadRequest("A muscle cannot be its own antagonist.");
        }

        try
        {
            var muscleId = MuscleId.FromGuid(id);

            var muscleExists = await repo.ExistsAsync(muscleId, ct);

            if (!muscleExists)
            {
                return NotFound("Muscle was not found.");
            }

            var distinctAntagonistIds = payload.AntagonistIds
                .Distinct()
                .ToList();

            var allAntagonistsExist = await repo.AllExistAsync(distinctAntagonistIds, ct);

            if (!allAntagonistsExist)
            {
                return NotFound("One or more antagonist muscles were not found.");
            }

            var updatedMuscle = await repo.UpdateAntagonistsAsync(
                muscleId,
                distinctAntagonistIds,
                ct);

            return Ok(MuscleMapper.ToGetDTO(updatedMuscle));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(MuscleController),
                $"Failed to update antagonists for muscle {id}: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }
}