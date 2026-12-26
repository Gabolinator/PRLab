using PRLab.Application.Models.Import;

using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.ImportExport.FromJson.Dtos.Muscle;
using PRLab.ImportExport.FromJson.Relations.Interface;

namespace PRLab.ImportExport.FromJson.Relations;

public sealed class MuscleAntagonistImportRelationResolver
    : IMuscleAntagonistImportRelationResolver
{
    public IReadOnlyList<SeedRelationItem<MuscleId>> Resolve(
        ImportExecutionOptions options,
        IReadOnlyCollection<MuscleImportJsonDto> seedDtos,
        MuscleSeedCatalog muscleCatalog)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(seedDtos);
        ArgumentNullException.ThrowIfNull(muscleCatalog);

        var relations = new List<SeedRelationItem<MuscleId>>();

        foreach (var seedDto in seedDtos)
        {
            if (seedDto.Antagonists.Count == 0)
            {
                continue;
            }

            var sourceMuscle = ResolveMuscleFromSeedDto(
                options,
                seedDto,
                muscleCatalog);

            foreach (var antagonistRef in seedDto.Antagonists)
            {
                var antagonistMuscle = ResolveMuscleReference(
                    options,
                    antagonistRef,
                    muscleCatalog);

                relations.Add(
                    new SeedRelationItem<MuscleId>(
                        sourceMuscle.Id,
                        antagonistMuscle.Id,
                        ImportOperation.CreateIfMissing));
            }
        }

        return SeedRelationDeduplicator.DeduplicateUndirected(relations);
    }

    private static Muscle ResolveMuscleFromSeedDto(
        ImportExecutionOptions options,
        MuscleImportJsonDto seedDto,
        MuscleSeedCatalog muscleCatalog)
    {
        if (seedDto.Id.HasValue && !options.IgnoreTopLevelIds)
        {
            return muscleCatalog.GetRequiredById(
                MuscleId.FromGuid(seedDto.Id.Value));
        }

        if (!string.IsNullOrWhiteSpace(seedDto.NameKey))
        {
            return muscleCatalog.GetRequiredByNameKey(seedDto.NameKey);
        }

        if (!string.IsNullOrWhiteSpace(seedDto.Name))
        {
            return muscleCatalog.GetRequiredByName(seedDto.Name);
        }

        throw new InvalidOperationException(
            "Muscle seed must provide Id, NameKey, or Name.");
    }

    private static Muscle ResolveMuscleReference(
        ImportExecutionOptions options,
        EntityReferenceJsonDto reference,
        MuscleSeedCatalog muscleCatalog)
    {
        return muscleCatalog.ResolveReference(reference.Id is { } id ? MuscleId.FromGuid(id) : null,
            reference.NameKey, reference.Name, options.IgnoreReferenceIds);
    }
}