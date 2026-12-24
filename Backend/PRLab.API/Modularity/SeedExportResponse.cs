using System.Text;
using Microsoft.AspNetCore.Mvc;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;

namespace PRLab.API.Modularity;

public static class SeedExportResponse
{
    public static ActionResult ToSeedExportResponse(this ControllerBase controller, Result<SeedExportDocument> result) =>
        result.TryGetValue(out var document)
            ? controller.File(Encoding.UTF8.GetBytes(document.Json), "application/json", document.FileName)
            : controller.ToHttpFailure(result);
}
