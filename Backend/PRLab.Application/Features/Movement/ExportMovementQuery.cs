using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Movement;

public sealed record ExportMovementQuery(IReadOnlyCollection<MovementId> EntityIds)
    : IRequest<Result<EntityExportDocument>>;
