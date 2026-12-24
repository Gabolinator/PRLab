using MediatR;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Features.Exercise;

public sealed record ExportExerciseSeedQuery(IReadOnlyCollection<ExerciseId> EntityIds)
    : IRequest<Result<SeedExportDocument>>;
