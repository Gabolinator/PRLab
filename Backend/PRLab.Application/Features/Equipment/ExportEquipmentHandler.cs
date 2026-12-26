using MediatR;
using PRLab.Application.Features.EntityExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using Entity = PRLab.Domain.Model.Entity.Equipment;

namespace PRLab.Application.Features.Equipment;

public sealed class ExportEquipmentHandler(
    IEquipmentRepository repository,
    ICurrentUserService userService,
    ISelectedEntityExporter<Entity> exporter) : IRequestHandler<ExportEquipmentQuery, Result<EntityExportDocument>>
{
    public Task<Result<EntityExportDocument>> Handle(ExportEquipmentQuery request, CancellationToken cancellationToken) =>
        SelectedEntityExport.ExecuteAsync(
            request.EquipmentIds,
            id => id.Value,
            repository.GetByIdAsync,
            userService,
            exporter,
            "equipmentIds",
            "Select at least one valid equipment identifier.",
            cancellationToken);
}
