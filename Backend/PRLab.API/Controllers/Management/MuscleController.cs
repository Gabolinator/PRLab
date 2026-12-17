using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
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

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/muscles")]
public sealed class MuscleController : ControllerBase
{
    private readonly IMuscleRepository repo;
    private readonly ICurrentUserService userService;

    public MuscleController(
        IMuscleRepository repo,
        ICurrentUserService userService)
    {
        this.repo = repo;
        this.userService = userService;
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

        var muscle = await repo.GetByIdAsync(IdentifierMapper.ToMuscleId(id), ct);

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
        var muscles = await repo.ListAsync(ct);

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

    [HttpPost]
    public async Task<ActionResult<MuscleGetDTO>> CreateMuscle(
        MusclePostDTO payload,
        CancellationToken ct = default)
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

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MuscleGetDTO>> UpdateMuscle(
        Guid id,
        MusclePutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Muscle id cannot be empty.");
        }

        var muscleId = IdentifierMapper.ToMuscleId(id);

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

        var muscleId = IdentifierMapper.ToMuscleId(id);
        var antagonistMuscleId = IdentifierMapper.ToMuscleId(antagonistId);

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

        var muscle = await repo.GetByIdAsync(IdentifierMapper.ToMuscleId(id), ct);

        if (muscle is null)
        {
            return NotFound();
        }

        muscle.RemoveAntagonist(IdentifierMapper.ToMuscleId(antagonistId));

        await repo.UpdateAsync(muscle, ct);

        return Ok(MuscleMapper.ToGetDTO(muscle));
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

        var muscleId = IdentifierMapper.ToMuscleId(id);

        var muscleExists = await repo.ExistsAsync(muscleId, ct);

        if (!muscleExists)
        {
            return NotFound("Muscle was not found.");
        }

        var distinctAntagonistIds = payload.AntagonistIds
            .Select(IdentifierMapper.ToMuscleId)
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
}
