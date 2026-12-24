using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.DB.Seeding.Export;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;
using EquipmentEntity = PRLab.Domain.Model.Entity.Equipment;

namespace PRLab.Application.Features.Equipment;

public sealed class ExportEquipmentSeedHandler(
    IEquipmentRepository repository,
    ICurrentUserService userService,
    IEquipmentSeedExporter exporter) : IRequestHandler<ExportEquipmentSeedQuery, Result<SeedExportDocument>>
{
    public async Task<Result<SeedExportDocument>> Handle(ExportEquipmentSeedQuery request, CancellationToken cancellationToken)
    {
        if (request.EquipmentIds.Count == 0 || request.EquipmentIds.Any(id => id.Value == Guid.Empty))
        {
            return Result<SeedExportDocument>.Failure(ApplicationError.Validation("equipmentIds", "Select at least one valid equipment identifier."));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(cancellationToken) : null;
        if (user is null)
        {
            return Result<SeedExportDocument>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var equipments = new List<EquipmentEntity>();
        foreach (var id in request.EquipmentIds.Distinct())
        {
            var equipment = await repository.GetByIdAsync(id, cancellationToken);
            if (equipment is null || (user.Role != UserRole.Admin &&
                !equipment.Ownership.IsOwnedBy(user) && !equipment.Visibility.IsVisibleToUser(user.Id)))
            {
                return Result<SeedExportDocument>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
            }

            equipments.Add(equipment);
        }

        return Result<SeedExportDocument>.SuccessResult(
            new SeedExportDocument(exporter.SeedFileName, exporter.ExportJson(equipments)));
    }
}
