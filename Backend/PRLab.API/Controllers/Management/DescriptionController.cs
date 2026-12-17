using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Description;
using PRLab.API.Mapper.Management;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/descriptions")]
public sealed class DescriptionController : ControllerBase
{
    private readonly IDescriptionRepository repo;

    public DescriptionController(
        IDescriptionRepository repo)
    {
        this.repo = repo;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DescriptionGetDTO>> GetDescription(
        Guid id,
        [FromQuery] string? languageCode = null,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Description id cannot be empty.");
        }

        var description = await repo.GetByIdAsync(
            IdentifierMapper.ToDescriptionId(id),
            ct);

        if (description is null)
        {
            return NotFound();
        }

        return Ok(DescriptionMapper.ToGetDTO(description, languageCode));
    }

    [HttpGet()]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyList<DescriptionGetDTO>>> GetAllDescriptions(
        [FromQuery] LocalizationHelper.Language? languageCode = null,
        CancellationToken ct = default)
    {
        var descriptions = await repo.ListAsync(ct);
        return Ok(DescriptionMapper.ToGetDTOs(descriptions.ToList(), LocalizationHelper.ValidateLanguageOrDefault(languageCode)));
    }


    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<DescriptionGetDTO>> PostDescription(
        [FromBody] DescriptionPostDTO? payload,
        CancellationToken ct = default)
    {
        if (payload is null)
        {
            return BadRequest("Payload cannot be null.");
        }

        var description = DescriptionMapper.ToEntity(payload);

        var createdDescription = await repo.CreateAsync(description, ct);

        var response = DescriptionMapper.ToGetDTO(createdDescription, payload.Language);

        return CreatedAtAction(
            nameof(GetDescription),
            new { id = response.Id },
            response);
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Get))]
    public async Task<ActionResult<DescriptionGetDTO>> PutDescription(
        Guid id,
        [FromBody] DescriptionPutDTO? payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Description id cannot be empty.");
        }

        if (payload is null)
        {
            return BadRequest("Payload cannot be null.");
        }

        var description = await repo.GetByIdAsync(
            IdentifierMapper.ToDescriptionId(id),
            ct);

        if (description is null)
        {
            return NotFound();
        }

        description.ChangeContent(payload.Content);

        var updatedDescription = await repo.UpdateAsync(description, ct);

        return Ok(DescriptionMapper.ToGetDTO(updatedDescription));
    }
}
