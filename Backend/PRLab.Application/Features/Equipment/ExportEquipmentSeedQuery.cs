using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Equipment;

public sealed record ExportEquipmentSeedQuery(IReadOnlyCollection<EquipmentId> EquipmentIds)
    : IRequest<Result<SeedExportDocument>>;
