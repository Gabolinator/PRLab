using PRLab.API.Mapper.Management;
using PRLab.API.DTO.Management.SeedHistory;
using Microsoft.AspNetCore.Mvc;
using PRLab.Application.Interface.DB.Repositories;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/seed-history")]
public class SeedHistoryController(ISeedHistoryRepository repository) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SeedHistoryDTO>>> GetAllSeedHistory(CancellationToken ct = default)
    {
        var history = await repository.ListAsync(ct);
        return Ok(history.Select(SeedHistoryMapper.ToGetDTO).ToArray());
    }
}
