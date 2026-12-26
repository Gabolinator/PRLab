using PRLab.Application.Models.Import;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.FromJson.Dtos.Muscle;

namespace PRLab.ImportExport.FromJson.Relations.Interface;

public interface IMuscleAntagonistImportRelationResolver
{
    IReadOnlyList<SeedRelationItem<MuscleId>> Resolve(
        ImportExecutionOptions options,
        IReadOnlyCollection<MuscleImportJsonDto> seedDtos,
        MuscleSeedCatalog muscleCatalog);
}