using PRLab.Common.Formatting;
using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson;

public static class SeedFileNames
{
    public static readonly Dictionary<EntityType, string> FileNamePerEntity =
        new()
        {
            [EntityType.Equipment] = SeedExportFileNames.Equipment,
            [EntityType.Muscle] = SeedExportFileNames.Muscle,
            [EntityType.MovementCategory] = SeedExportFileNames.MovementCategory,
            [EntityType.Movement] = SeedExportFileNames.Movement,
            [EntityType.Exercise] = SeedExportFileNames.Exercise,
            [EntityType.Workout] = SeedExportFileNames.Workout,
            
        };

    public static string GetSeedFileNameForEntity(EntityType entity)
    {
        return FileNamePerEntity.TryGetValue(entity, out var fileName)
            ? fileName
            : throw new ArgumentOutOfRangeException(
                nameof(entity),
                entity,
                $"No seed file name configured for entity type '{entity}'.");
    }

}