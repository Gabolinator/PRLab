using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Muscle;

public sealed record ExportMuscleSeedQuery(IReadOnlyCollection<MuscleId> EntityIds)
    : IRequest<Result<SeedExportDocument>>;
