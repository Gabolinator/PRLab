using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Equipment;

public sealed record ExportEquipmentQuery(IReadOnlyCollection<EquipmentId> EquipmentIds)
    : IRequest<Result<EntityExportDocument>>;
