using MediatR;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Identifier;
using MuscleEntity = PRLab.Domain.Model.Entity.Muscle;

namespace PRLab.Application.Features.Muscle;

public sealed record GetMuscleQuery(MuscleId Id) : IRequest<MuscleEntity?>;

public sealed record ListMusclesQuery : IRequest<IReadOnlyList<MuscleEntity>>;

public sealed record ListMusclesByFunctionsQuery(
    IReadOnlyList<MuscleFunction> Functions,
    IReadOnlyList<MuscleFunctionRole> Roles,
    bool MatchAll) : IRequest<IReadOnlyList<MuscleEntity>>;
