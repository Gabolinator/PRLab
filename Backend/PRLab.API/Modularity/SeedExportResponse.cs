using Microsoft.AspNetCore.Mvc;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;

namespace PRLab.API.Modularity;

public static class SeedExportResponse
{
    public static ActionResult ToEntityExportResponse(this ControllerBase controller, Result<EntityExportDocument> result) =>
        result.TryGetValue(out var document)
            ? controller.File(document.Content, document.ContentType, document.FileName)
            : controller.ToHttpFailure(result);
}
