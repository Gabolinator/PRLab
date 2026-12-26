using MediatR;
using PRLab.Application.Features.EntityExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using Entity = PRLab.Domain.Model.Entity.MovementCategory;

namespace PRLab.Application.Features.MovementCategory;

public sealed class ExportMovementCategoryHandler(
    IMovementCategoryRepository repository,
    ICurrentUserService userService,
    ISelectedEntityExporter<Entity> exporter) : IRequestHandler<ExportMovementCategoryQuery, Result<EntityExportDocument>>
{
    public Task<Result<EntityExportDocument>> Handle(ExportMovementCategoryQuery request, CancellationToken cancellationToken) =>
        SelectedEntityExport.ExecuteAsync(
            request.EntityIds,
            id => id.Value,
            repository.GetByIdAsync,
            userService,
            exporter,
            "entityIds",
            "Select at least one valid movement category identifier.",
            cancellationToken);
}
