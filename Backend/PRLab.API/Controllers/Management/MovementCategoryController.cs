using PRLab.API.DTO.Management;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.MovementCategory;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using PRLab.Application.Features.MovementCategory;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Utilities;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/movement-categories")]
public sealed class MovementCategoryController(ISender sender) : ControllerBase
{
    [HttpPost("import/preview")]
    [ProducesResponseType<MovementCategoryImportPreviewResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MovementCategoryImportPreviewResultDTO>> PreviewMovementCategoryImport(
        [FromBody] MovementCategoryImportPreviewDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MovementCategoryImportMapper.ToPreviewQuery(payload), ct);
        return result.TryGetValue(out var preview)
            ? Ok(MovementCategoryImportMapper.ToPreviewResult(preview))
            : this.ToHttpFailure(result);
    }

    [HttpPost("import/execute")]
    [ProducesResponseType<MovementCategoryImportBatchResultDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<MovementCategoryImportBatchResultDTO>> ExecuteMovementCategoryImport(
        [FromBody] MovementCategoryImportExecuteDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MovementCategoryImportMapper.ToExecuteCommand(payload), ct);
        return result.TryGetValue(out var batch)
            ? Ok(MovementCategoryImportMapper.ToBatchResult(batch))
            : this.ToHttpFailure(result);
    }

    [HttpPost("export-seed")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult> ExportMovementCategorySeed(
        [FromBody] EntitySeedExportDTO payload,
        CancellationToken ct = default)
    {
        var result = await sender.Send(new ExportMovementCategorySeedQuery(
            (payload.EntityIds ?? []).Select(IdentifierMapper.ToMovementCategoryId).ToArray()), ct);
        return this.ToSeedExportResponse(result);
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

        var category = await sender.Send(new GetMovementCategoryQuery(IdentifierMapper.ToMovementCategoryId(id)), ct);
        return category is null ? NotFound() : Ok(MovementCategoryMapper.ToGetDTO(category, language));
    }

    [HttpGet]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Search))]
    public async Task<ActionResult<IReadOnlyCollection<MovementCategoryGetDTO>>> GetAllMovementCategories(
        [FromQuery] LocalizationHelper.Language? language = null,
        [FromQuery] BaseMovementCategory? baseCategory = null,
        CancellationToken ct = default)
    {
        var categories = await sender.Send(new ListMovementCategoriesQuery(baseCategory), ct);
        return Ok(MovementCategoryMapper.ToGetDTOs(categories, language));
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

        var category = await sender.Send(new GetMovementCategoryByNameQuery(name), ct);
        return category is null ? NotFound() : Ok(MovementCategoryMapper.ToGetDTO(category, language));
    }

    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<MovementCategoryGetDTO>> CreateMovementCategory(
        MovementCategoryPostDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(MovementCategoryMapper.ToCreateCommand(payload), ct);
        if (!result.TryGetValue(out var category))
        {
            return this.ToHttpFailure(result);
        }

        return CreatedAtAction(nameof(GetMovementCategory), new { id = category.Id.Value }, MovementCategoryMapper.ToGetDTO(category));
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Update))]
    public async Task<ActionResult<MovementCategoryGetDTO>> UpdateMovementCategory(
        Guid id, MovementCategoryPutDTO payload, CancellationToken ct = default)
    {
        var command = new UpdateMovementCategoryCommand(IdentifierMapper.ToMovementCategoryId(id), MovementCategoryUpdateMapper.ToUpdate(payload));
        var result = await sender.Send(command, ct);
        return result.TryGetValue(out var category) ? Ok(MovementCategoryMapper.ToGetDTO(category)) : this.ToHttpFailure(result);
    }

    [HttpDelete("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.WriteExecutionPositionWithoutResponse))]
    public async Task<ActionResult> DeleteMovementCategory(Guid id, CancellationToken ct = default)
    {
        var result = await sender.Send(new DeleteMovementCategoryCommand(IdentifierMapper.ToMovementCategoryId(id)), ct);
        return result.Success ? NoContent() : this.ToHttpFailure(result);
    }
}
