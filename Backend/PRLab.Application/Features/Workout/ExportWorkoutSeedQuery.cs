using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Workout;

public sealed record ExportWorkoutSeedQuery(IReadOnlyCollection<WorkoutId> EntityIds)
    : IRequest<Result<SeedExportDocument>>;
