using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Movement;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/movements")]
public sealed partial class MovementController : ControllerBase
{
    private readonly IMovementRepository repo;
    private readonly ICurrentUserService userService;

    public MovementController(
        IMovementRepository repo,
        ICurrentUserService userService)
    {
        this.repo = repo;
        this.userService = userService;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MovementGetDTO>> GetMovement(
        Guid id,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        var movement = await repo.GetByIdAsync(IdentifierMapper.ToMovementId(id), ct);

        if (movement is null)
        {
            return NotFound();
        }

        return Ok(MovementMapper.ToGetDTO(movement, language));
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<MovementGetDTO>>> GetAllMovements(
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        var movements = await repo.ListAsync(ct);

        return Ok(MovementMapper.ToGetDTOs(movements, language));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<MovementGetDTO>> CreateMovement(
        MovementPostDTO payload,
        CancellationToken ct = default)
    {
        var nameExists = await repo.NameExistsAsync(
            payload.Name,
            null,
            ct);

        if (nameExists)
        {
            return Conflict("A movement with this name already exists.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }

        var movement = MovementMapper.ToEntity(payload, activeUser);

        var createdMovement = await repo.CreateAsync(movement, ct);

        return CreatedAtAction(
            nameof(GetMovement),
            new { id = createdMovement.Id.Value },
            MovementMapper.ToGetDTO(createdMovement));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MovementGetDTO>> UpdateMovement(
        Guid id,
        MovementPutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement id cannot be empty.");
        }

        var movementId = IdentifierMapper.ToMovementId(id);

        var movement = await repo.GetTrackedByIdAsync(movementId, ct);

        if (movement is null)
        {
            return NotFound();
        }

        var nameExists = await repo.NameExistsAsync(
            payload.Name,
            movementId,
            ct);

        if (nameExists)
        {
            return Conflict("Another movement with this name already exists.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);
        var update = MovementUpdateMapper.ToUpdate(movement, payload, activeUser);

        movement.Update(update);

        await repo.UpdateAsync(movement, ct);

        return Ok(MovementMapper.ToGetDTO(movement));
    }
}
