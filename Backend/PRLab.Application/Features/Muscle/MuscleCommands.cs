using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using MuscleEntity = PRLab.Domain.Model.Entity.Muscle;

namespace PRLab.Application.Features.Muscle;

public sealed record CreateMuscleCommand(
    string Name,
    string? LatinName,
    BodySection BodySection,
    string? DescriptionContent,
    LocalizationHelper.Language? DescriptionLanguage,
    IReadOnlyCollection<MuscleFunctionDefinition> Functions,
    IReadOnlyCollection<MuscleId> AntagonistIds) : IRequest<Result<MuscleEntity>>;

public sealed record UpdateMuscleCommand(MuscleId Id, MuscleUpdate Update,
    IReadOnlyCollection<MuscleFunctionDefinition>? Functions = null,
    IReadOnlyCollection<MuscleId>? AntagonistIds = null) : IRequest<Result<MuscleEntity>>;

public sealed record DeleteMuscleCommand(MuscleId Id) : IRequest<Result<bool>>;

public sealed record AddMuscleAntagonistCommand(MuscleId Id, MuscleId AntagonistId) : IRequest<Result<MuscleEntity>>;

public sealed record RemoveMuscleAntagonistCommand(MuscleId Id, MuscleId AntagonistId) : IRequest<Result<MuscleEntity>>;

public sealed record UpdateMuscleAntagonistsCommand(MuscleId Id, IReadOnlyCollection<MuscleId> AntagonistIds) : IRequest<Result<MuscleEntity>>;
