using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.DTO.Management.Visibility;
using PRLab.API.Modularity;
using PRLab.Application.Features.Visibility;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.Controllers.Management;

[ApiController]
[Route("api/management/visibility")]
public sealed class VisibilityController(ISender sender) : ControllerBase
{
    [HttpPut("{entityType}/{id}")]
    [ApiConventionMethod(typeof(PRLabApiConventions), nameof(PRLabApiConventions.SetVisibility))]
    public async Task<ActionResult> SetVisibility(
        EntityType entityType, Guid id, [FromBody, Required] VisibilityPutDTO payload, CancellationToken ct = default)
    {
        var result = await sender.Send(new ChangeEntityVisibilityCommand(entityType, id, payload.VisibilityScope), ct);
        return result.Success ? NoContent() : this.ToHttpFailure(result);
    }
}
