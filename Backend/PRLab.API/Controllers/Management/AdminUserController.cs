using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.User;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.Controllers.Management;

// TODO: Enable when authentication and authorization are configured.
// [Authorize(Policy = AuthorizationPolicies.Admin)]
[ApiController]
[Route("api/management/users")]
public sealed class AdminUserController(
    IUserRepository userRepository,
    ISystemUserProvider systemUserProvider,
    ICurrentUserService currentUserService)
    : ControllerBase
{
    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.GetAll))]
    public async Task<ActionResult<IReadOnlyList<UserGetDTO>>> ListUsers(
        CancellationToken ct = default)
    {
        var caller = currentUserService.IsAuthenticated ? await currentUserService.GetCurrentUserAsync(ct) : null;
        if (caller is null) return Unauthorized();
        if (caller.Role != PRLab.Domain.Model.Value.Enum.System.UserRole.Admin) return StatusCode(StatusCodes.Status403Forbidden);
        var users = await userRepository.ListAsync(ct);

        return Ok(UserMapper.ToGetDTOs(users));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UserGetDTO>> GetUser(
        Guid id,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("User id cannot be empty.");
        }

        try
        {
            var user = await userRepository.GetByIdAsync(
                IdentifierMapper.ToUserId(id),
                ct);

            if (user is null)
            {
                return NotFound();
            }

            return Ok(UserMapper.ToGetDTO(user));
        }
        catch (ArgumentException)
        {
            return BadRequest("The request contains invalid values.");
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UserGetDTO>> UpdateUser(
        Guid id,
        [FromBody] UserPutDTO payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("User id cannot be empty.");
        }

        try
        {
            var user = await userRepository.GetForUpdateAsync(
                IdentifierMapper.ToUserId(id),
                ct);

            if (user is null)
            {
                return NotFound();
            }

            var update = UserUpdateMapper.ToUpdate(payload);

            var changedBy = systemUserProvider.GetSystemAdminUser();

            user.Update(update, changedBy);

            await userRepository.UpdateAsync(user, ct);

            return Ok(UserMapper.ToGetDTO(user));
        }
        catch (ArgumentException)
        {
            return BadRequest("The request contains invalid values.");
        }
        catch (InvalidOperationException)
        {
            return Conflict("The operation conflicts with the current resource state.");
        }
    }

    [HttpPost]
    public async Task<ActionResult<UserGetDTO>> CreateUser(
        [FromBody] UserPostDTO payload,
        CancellationToken ct = default)
    {
        try
        {
            var existingUser = await userRepository.GetByNameAsync(
                payload.Name,
                ct);

            if (existingUser is not null)
            {
                return Conflict(
                    $"A user named '{payload.Name}' already exists.");
            }

            var user = UserMapper.ToEntity(payload);

            var createdUser = await userRepository.CreateAsync(
                user,
                ct);

            return CreatedAtAction(
                nameof(GetUser),
                new { id = createdUser.Id.Value },
                UserMapper.ToGetDTO(createdUser));
        }
        catch (ArgumentException)
        {
            return BadRequest("The request contains invalid values.");
        }
        catch (InvalidOperationException)
        {
            return Conflict("The operation conflicts with the current resource state.");
        }
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<IActionResult> DeleteUser(
        Guid id,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("User id cannot be empty.");
        }

        try
        {
            var user = await userRepository.GetForUpdateAsync(
                IdentifierMapper.ToUserId(id),
                ct);

            if (user is null)
            {
                return NotFound();
            }

            if (user.Audit.IsDeleted)
            {
                return NoContent();
            }

            user.MarkDeleted();

            await userRepository.UpdateAsync(user, ct);

            return NoContent();
        }
        catch (ArgumentException)
        {
            return BadRequest("The request contains invalid values.");
        }
        catch (InvalidOperationException)
        {
            return Conflict("The operation conflicts with the current resource state.");
        }
    }
}
