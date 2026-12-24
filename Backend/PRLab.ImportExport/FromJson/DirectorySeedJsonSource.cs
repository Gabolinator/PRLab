using PRLab.Application.Interface.DB.Seeding;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson;

public sealed class DirectorySeedJsonSource(ISeedingConfig config) : ISeedJsonSource
{
    public string ReadJson(EntityType entity)
    {
        var path = SeedFilePathBuilder.Build(config.SeedFileDirectory, SeedFileNames.GetSeedFileNameForEntity(entity));
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Seed file was not found at '{path}'.", path);
        }

        return File.ReadAllText(path);
    }
}
