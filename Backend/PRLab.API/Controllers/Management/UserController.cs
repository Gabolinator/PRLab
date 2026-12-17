using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.User;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.UserService;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/users")]
public sealed class UserController(
    IUserRepository userRepository,
    ICurrentUserService currentUserService)
    : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<UserGetDTO>> GetCurrentUser(
        CancellationToken ct = default)
    {
        try
        {
            var user = await currentUserService
                .GetRequiredCurrentUserAsync(ct);

            return Ok(UserMapper.ToGetDTO(user));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

    [HttpPut("me")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<UserGetDTO>> UpdateCurrentUser(
        [FromBody] CurrentUserPutDTO payload,
        CancellationToken ct = default)
    {
        try
        {
            var currentUserId =
                currentUserService.GetRequiredUserId();

            var user = await userRepository.GetForUpdateAsync(
                currentUserId,
                ct);

            if (user is null)
            {
                return NotFound();
            }

            var update =
                UserUpdateMapper.ToUpdate(payload);

            user.Update(
                update,
                changedBy: user);

            await userRepository.UpdateAsync(
                user,
                ct);

            return Ok(UserMapper.ToGetDTO(user));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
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

    [HttpDelete("me")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<IActionResult> DeleteCurrentUser(
        CancellationToken ct = default)
    {
        try
        {
            var userId = currentUserService.GetRequiredUserId();

            var user = await userRepository.GetForUpdateAsync(
                userId,
                ct);

            if (user is null)
            {
                return NotFound();
            }

            user.MarkDeleted();

            await userRepository.UpdateAsync(user, ct);

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized();
        }
    }

}
