using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Equipment;
using PRLab.API.Mapper.Management;
using PRLab.API.Mapper.Management.UpdateMapper;
using PRLab.Application.Interface.DB;
using PRLab.Application.Interface.DB.Repositories;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Common.Logging;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/equipment")]
public sealed class EquipmentManagementController : ControllerBase
{
    private readonly IEquipmentRepository repo;
    private readonly IAppLogger logger;
    private readonly ICurrentUserService userService;
    
    public EquipmentManagementController(
        IEquipmentRepository repo,
        ICurrentUserService userService,
        IAppLogger logger)
    {
        this.repo = repo;
        this.logger = logger;
        this.userService = userService;
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EquipmentGetDTO>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEquipment(
        Guid id,
        CancellationToken ct = default)
    {
        if (id == Guid.Empty)
        {
            return BadRequest("Equipment id cannot be empty.");
        }

        try
        {
            var equipment = await repo.GetByIdAsync(EquipmentId.FromGuid(id), ct);

            if (equipment is null)
            {
                return NotFound();
            }

            return Ok(EquipmentMapper.ToGetDTO(equipment));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(EquipmentManagementController),
                $"Failed to get Equipment {id}: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }
    
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<EquipmentGetDTO>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllEquipments(
        CancellationToken ct = default)
    {
        try
        {
            var equipments = await repo.ListAsync(ct);

            return Ok(EquipmentMapper.ToGetDTOs(equipments));
        }
        catch (Exception exception)
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }


    [HttpPost]
    [ProducesResponseType<EquipmentGetDTO>(StatusCodes.Status201Created)]
    public async Task<IActionResult> PostEquipment(
        [FromBody] EquipmentPostDTO? payload,
        CancellationToken ct = default)
    {
        if (payload is null)
        {
            return BadRequest("Payload cannot be null.");
        }

        try
        {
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


            var equipment = EquipmentMapper.ToEntity(
                payload,
                activeUser);

            var createdEquipment = await repo.CreateAsync(
                equipment,
                ct);

            var response = EquipmentMapper.ToGetDTO(createdEquipment);

            return CreatedAtAction(
                nameof(GetEquipment),
                new { id = response.Id.Value },
                response);
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(EquipmentManagementController),
                $"Failed to create Equipment: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred {exception.GetBaseException().Message}.");
        }
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<EquipmentGetDTO>(StatusCodes.Status200OK)]
    public async Task<IActionResult> PutEquipment(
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

        try
        {
            var equipmentId = EquipmentId.FromGuid(id);

            var equipment = await repo.GetTrackedByIdAsync(
                EquipmentId.FromGuid(id),
                ct);

            if (equipment is null)
            {
                return NotFound();
            }

            var nameExists = await repo.NameExistsAsync(
                payload.Name,
                equipmentId,
                ct);

            if (nameExists)
            {
                return Conflict("Another equipment with this name already exists.");
            }

            var activeUser = await userService.GetCurrentUserAsync(ct);

            equipment.Update(
                EquipmentUpdateMapper.ToUpdate(
                    payload,
                    activeUser));

            var updatedEquipment = await repo.UpdateAsync(
                equipment,
                ct);

            return Ok(EquipmentMapper.ToGetDTO(updatedEquipment));
        }
        catch (Exception exception)
        {
            logger.Log(
                nameof(EquipmentManagementController),
                $"Failed to update Equipment {id}: {exception.Message}");

            return StatusCode(
                StatusCodes.Status500InternalServerError,
                $"An unexpected error occurred. {exception.GetBaseException().Message}");
        }
    }
}