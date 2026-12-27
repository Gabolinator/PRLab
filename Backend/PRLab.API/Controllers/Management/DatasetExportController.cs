using MediatR;
using Microsoft.AspNetCore.Mvc;
using PRLab.API.Modularity;
using PRLab.Application.Features.EntityExport;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.API.Controllers.Management;

public sealed record DatasetExportDTO(EntityType EntityType, string Format, DataOrigin? Origin, Guid? OwnerUserId, VisibilityScope? Visibility);
public sealed record DatasetExportCountDTO(int Count);

[ApiController]
[Route("api/management/exports")]
public sealed class DatasetExportController(ISender sender, IEnumerable<IDatasetExportFormat> formats) : ControllerBase
{
    [HttpGet("formats")]
    [ProducesResponseType<ExportFormatCapability[]>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public ActionResult<ExportFormatCapability[]> GetExportFormats() =>
        Ok(formats.Select(format => format.Capability).ToArray());

    [HttpPost("count")]
    [ProducesResponseType<DatasetExportCountDTO>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult<DatasetExportCountDTO>> CountDataset(DatasetExportDTO payload, CancellationToken ct)
    {
        var result = await sender.Send(ToQuery(payload, true), ct);
        return result.TryGetValue(out var data) ? Ok(new DatasetExportCountDTO(data.Count)) : this.ToHttpFailure(result);
    }

    [HttpPost("file")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, PRLabApiConventions.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, PRLabApiConventions.ProblemJson)]
    public async Task<ActionResult> ExportDataset(DatasetExportDTO payload, CancellationToken ct)
    {
        var result = await sender.Send(ToQuery(payload, false), ct);
        return result.TryGetValue(out var data) ? File(data.Content!, data.ContentType) : this.ToHttpFailure(result);
    }

    private static DatasetExportQuery ToQuery(DatasetExportDTO payload, bool preview) =>
        new(payload.EntityType, payload.Format, payload.Origin, payload.OwnerUserId, payload.Visibility, preview);
}
