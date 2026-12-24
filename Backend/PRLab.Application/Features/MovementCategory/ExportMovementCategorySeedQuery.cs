using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.MovementCategory;

public sealed record ExportMovementCategorySeedQuery(IReadOnlyCollection<MovementCategoryId> EntityIds)
    : IRequest<Result<SeedExportDocument>>;
