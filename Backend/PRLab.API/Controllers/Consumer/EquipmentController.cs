using PRLab.API.Modularity;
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
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.GetAll))]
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
    public async Task<ActionResult<EquipmentSummaryDTO>> GetEquipment(
        Guid id,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Equipment id cannot be empty.");
        }

        var equipment = await repository.GetByIdAsync(IdentifierMapper.ToEquipmentId(id), ct);
        if (equipment is null || !IsPublic(equipment))
        {
            return NotFound();
        }

        return Ok(EquipmentSummaryMapper.ToSummaryDTO(equipment));
    }

    private static bool IsPublic(Equipment equipment) =>
        equipment.Visibility.Scope == VisibilityScope.Public;
}
