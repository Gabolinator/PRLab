using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.MovementCategory;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/movement-categories")]
public sealed class MovementCategoryController : ControllerBase
{
    private readonly IMovementCategoryRepository repo;
    private readonly ICurrentUserService userService;

    public MovementCategoryController(
        IMovementCategoryRepository repo,
        ICurrentUserService userService)
    {
        this.repo = repo;
        this.userService = userService;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MovementCategoryGetDTO>> GetMovementCategory(
        Guid id,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement category id cannot be empty.");
        }

        var movementCategory = await repo.GetTrackedByIdAsync(
            IdentifierMapper.ToMovementCategoryId(id),
            ct);

        if (movementCategory is null)
        {
            return NotFound();
        }

        return Ok(MovementCategoryMapper.ToGetDTO(movementCategory, language));
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<MovementCategoryGetDTO>>> GetAllMovementCategories(
        [FromQuery] LocalizationHelper.Language? language = null,
        [FromQuery] BaseMovementCategory? baseCategory = null,
        CancellationToken ct = default)
    {
        var movementCategories = baseCategory.HasValue
            ? await repo.ListByBaseCategoryAsync(baseCategory.Value, ct)
            : await repo.ListAsync(ct);

        return Ok(MovementCategoryMapper.ToGetDTOs(movementCategories, language));
    }

    [HttpGet("by-name/{name}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Get))]
    public async Task<ActionResult<MovementCategoryGetDTO>> GetMovementCategoryByName(
        string name,
        [FromQuery] LocalizationHelper.Language? language = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Movement category name cannot be empty.");
        }

        var movementCategory = await repo.GetByNameAsync(name, ct);

        if (movementCategory is null)
        {
            return NotFound();
        }

        return Ok(MovementCategoryMapper.ToGetDTO(movementCategory, language));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<MovementCategoryGetDTO>> CreateMovementCategory(
        MovementCategoryPostDTO payload,
        CancellationToken ct = default)
    {
        var nameExists = await repo.NameExistsAsync(
            payload.Name,
            null,
            ct);

        if (nameExists)
        {
            return Conflict("A movement category with this name already exists.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }

        var movementCategory = MovementCategoryMapper.ToEntity(payload, activeUser);

        var createdMovementCategory = await repo.CreateAsync(movementCategory, ct);

        return CreatedAtAction(
            nameof(GetMovementCategory),
            new { id = createdMovementCategory.Id.Value },
            MovementCategoryMapper.ToGetDTO(createdMovementCategory));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<MovementCategoryGetDTO>> UpdateMovementCategory(
        Guid id,
        MovementCategoryPutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Movement category id cannot be empty.");
        }

        var movementCategoryId = IdentifierMapper.ToMovementCategoryId(id);

        var movementCategory = await repo.GetByIdAsync(movementCategoryId, ct);

        if (movementCategory is null)
        {
            return NotFound();
        }

        if (!string.IsNullOrWhiteSpace(payload.Name))
        {
            var nameExists = await repo.NameExistsAsync(
                payload.Name,
                movementCategoryId,
                ct);

            if (nameExists)
            {
                return Conflict("Another movement category with this name already exists.");
            }
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);
        var update = MovementCategoryUpdateMapper.ToUpdate(payload, activeUser);

        movementCategory.Update(update);

        await repo.UpdateAsync(movementCategory, ct);

        return Ok(MovementCategoryMapper.ToGetDTO(movementCategory));
    }
}
