using MediatR;
using PRLab.Application.Features.SeedExport;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using Entity = PRLab.Domain.Model.Entity.Equipment;

namespace PRLab.Application.Features.Equipment;

public sealed class ExportEquipmentSeedHandler(
    IEquipmentRepository repository,
    ICurrentUserService userService,
    ISelectedSeedExporter<Entity> exporter) : IRequestHandler<ExportEquipmentSeedQuery, Result<SeedExportDocument>>
{
    public Task<Result<SeedExportDocument>> Handle(ExportEquipmentSeedQuery request, CancellationToken cancellationToken) =>
        SelectedSeedExport.ExecuteAsync(
            request.EquipmentIds,
            id => id.Value,
            repository.GetByIdAsync,
            userService,
            exporter,
            "equipmentIds",
            "Select at least one valid equipment identifier.",
            cancellationToken);
}
