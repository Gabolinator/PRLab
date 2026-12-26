using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.Anatomy;

namespace PRLab.ImportExport.FromJson.Dtos.Muscle;

public sealed record MuscleImportJsonDto : EntityImportData
{

    public IReadOnlyList<string>? Aliases { get; init; }

    public string? LatinName { get; init; }

    public BodySection BodySection { get; init; }
    
    public IReadOnlyList<MuscleFunctionImportJsonDto> Functions { get; init; } = [];

    public DescriptionImportJsonDto? Description { get; init; }

    public IReadOnlyList<EntityReferenceJsonDto> Antagonists { get; init; } = [];

    public static MuscleImportJsonDto FromMuscle(Domain.Model.Entity.Muscle muscle)
    {
        ArgumentNullException.ThrowIfNull(muscle);

        return new MuscleImportJsonDto
        {
            Id = muscle.Id.Value,
            Name = muscle.Name,
            Aliases = muscle.Aliases
                .OrderBy(relation => relation.AliasValueKey, StringComparer.Ordinal)
                .Select(relation => relation.Alias.Value)
                .ToArray(),
            NameKey = muscle.NameKey,
            LatinName = muscle.LatinName,
            BodySection = muscle.BodySection,
            Functions = muscle.Functions
                .OrderBy(muscleFunction => muscleFunction.Role)
                .ThenBy(muscleFunction => muscleFunction.Function)
                .Select(MuscleFunctionImportJsonDto.FromMuscleFunction)
                .ToList(),
            Description = muscle.Description is null
                ? null
                : DescriptionImportJsonDto.FromDescription(muscle.Description),
            Antagonists = muscle.Antagonists
                .Select(antagonist => new EntityReferenceJsonDto
                {
                    Id = antagonist.AntagonistMuscleId.Value,
                    Name = antagonist.AntagonistMuscle.Name,
                    NameKey = antagonist.AntagonistMuscle.NameKey,
                })
                .ToList(),
            Action = ImportOperation.Ignore,
        };
    }
}