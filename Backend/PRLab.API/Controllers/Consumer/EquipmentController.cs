using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Shared.Equipment;
using PRLab.API.Mapper.Shared;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.Controllers.Consumer;

[ApiController]
[Route("api/equipment")]
public sealed class EquipmentController(IEquipmentRepository repository) : ControllerBase
{
    [HttpGet(Name = "ListConsumerEquipment")]
    [ProducesResponseType<IReadOnlyList<EquipmentSummaryDTO>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<EquipmentSummaryDTO>>> ListEquipment(
        CancellationToken ct = default)
    {
        var equipment = await repository.ListAsync(ct);
        var response =
            equipment
                .Where(IsPublic)
                .Select(EquipmentSummaryMapper.ToSummaryDTO)
                .ToArray();

        return Ok(response);
    }

    [HttpGet("{id:guid}", Name = "GetConsumerEquipment")]
    [ProducesResponseType<EquipmentSummaryDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EquipmentSummaryDTO>> GetEquipment(
        Guid id,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                detail: "Equipment id cannot be empty.");
        }

        var equipment = await repository.GetByIdAsync(EquipmentId.FromGuid(id), ct);
        if (equipment is null || !IsPublic(equipment))
        {
            return NotFound();
        }

        return Ok(EquipmentSummaryMapper.ToSummaryDTO(equipment));
    }

    private static bool IsPublic(Equipment equipment) =>
        equipment.Visibility.Scope == VisibilityScope.Public;
}
