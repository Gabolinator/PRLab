using MediatR;
using PRLab.Application.Features.SeedExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using Entity = PRLab.Domain.Model.Entity.MovementCategory;

namespace PRLab.Application.Features.MovementCategory;

public sealed class ExportMovementCategorySeedHandler(
    IMovementCategoryRepository repository,
    ICurrentUserService userService,
    ISelectedSeedExporter<Entity> exporter) : IRequestHandler<ExportMovementCategorySeedQuery, Result<SeedExportDocument>>
{
    public Task<Result<SeedExportDocument>> Handle(ExportMovementCategorySeedQuery request, CancellationToken cancellationToken) =>
        SelectedSeedExport.ExecuteAsync(
            request.EntityIds,
            id => id.Value,
            repository.GetByIdAsync,
            userService,
            exporter,
            "entityIds",
            "Select at least one valid movement category identifier.",
            cancellationToken);
}
