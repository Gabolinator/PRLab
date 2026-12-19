using PRLab.API.Mapper.Shared;
using PRLab.API.Modularity;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Entity;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/equipment")]
public sealed class EquipmentManagementController : ControllerBase
{
    private readonly IEquipmentRepository repo;
    private readonly ICurrentUserService userService;

    public EquipmentManagementController(
        IEquipmentRepository repo,
        ICurrentUserService userService)
    {
        this.repo = repo;
        this.userService = userService;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EquipmentGetDTO>> GetEquipment(
        Guid id,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Equipment id cannot be empty.");
        }

        var equipment = await repo.GetByIdAsync(IdentifierMapper.ToEquipmentId(id), ct);

        if (equipment is null)
        {
            return NotFound();
        }

        return Ok(EquipmentMapper.ToGetDTO(equipment));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<EquipmentGetDTO>>> GetAllEquipments(
        CancellationToken ct = default)
    {
        var equipments = await repo.ListAsync(ct);

        return Ok(EquipmentMapper.ToGetDTOs(equipments));
    }


    [HttpPost]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.CreateWithCurrentUser))]
    public async Task<ActionResult<EquipmentGetDTO>> PostEquipment(
        [FromBody] EquipmentPostDTO? payload,
        CancellationToken ct = default)
    {
        if (payload is null)
        {
            return BadRequest("Payload cannot be null.");
        }

        var nameExists = await repo.NameExistsAsync(
            payload.Name,
            null,
            ct);

        if (nameExists)
        {
            return Conflict("An equipment with this name already exists.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        if (activeUser is null)
        {
            return Unauthorized();
        }


        Equipment equipment;
        try
        {
            equipment = EquipmentMapper.ToEntity(payload, activeUser);
        }
        catch (ArgumentException exception) when (exception.ParamName == "aliases")
        {
            ModelState.AddModelError("aliases", exception.Message);
            return ValidationProblem(ModelState);
        }

        var createdEquipment = await repo.CreateAsync(
            equipment,
            ct);

        var response = EquipmentMapper.ToGetDTO(createdEquipment);

        return CreatedAtAction(
            nameof(GetEquipment),
            new { id = response.Id },
            response);
    }

    [HttpPut("{id:guid}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.Update))]
    public async Task<ActionResult<EquipmentGetDTO>> PutEquipment(
        Guid id,
        [FromBody] EquipmentPutDTO? payload,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Equipment id cannot be empty.");
        }

        if (payload is null)
        {
            return BadRequest("Payload cannot be null.");
        }

        var equipmentId = IdentifierMapper.ToEquipmentId(id);

        var equipment = await repo.GetTrackedByIdAsync(
            IdentifierMapper.ToEquipmentId(id),
            ct);

        if (equipment is null)
        {
            return NotFound();
        }

        if (payload.Name is not null && await repo.NameExistsAsync(payload.Name, equipmentId, ct))
        {
            return Conflict("Another equipment with this name already exists.");
        }

        var activeUser = await userService.GetCurrentUserAsync(ct);

        try
        {
            equipment.Update(EquipmentUpdateMapper.ToUpdate(payload, activeUser));
        }
        catch (ArgumentException exception) when (exception.ParamName == "aliases")
        {
            ModelState.AddModelError("aliases", exception.Message);
            return ValidationProblem(ModelState);
        }

        var updatedEquipment = await repo.UpdateAsync(
            equipment,
            ct);

        return Ok(EquipmentMapper.ToGetDTO(updatedEquipment));
    }
}
