using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Movement;

public sealed record ExportMovementSeedQuery(IReadOnlyCollection<MovementId> EntityIds)
    : IRequest<Result<SeedExportDocument>>;
