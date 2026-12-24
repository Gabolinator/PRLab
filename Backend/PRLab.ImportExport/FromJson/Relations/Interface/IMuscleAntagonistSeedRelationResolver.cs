using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos.Muscle;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IMuscleAntagonistSeedRelationResolver
{
    IReadOnlyList<SeedRelationItem<MuscleId>> Resolve(
        SeedExecutionOptions options,
        IReadOnlyCollection<MuscleSeedJsonDto> seedDtos,
        MuscleSeedCatalog muscleCatalog);
}