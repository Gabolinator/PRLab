using PRLab.Application.Interface.DB.Seeding;

namespace PRLab.Infrastructure.DB.Seeding.Config;

public sealed class SeedingConfig(SeedingOptions options) : ISeedingConfig
{
    public string SeedFileDirectory
    {
        get
        {
            var seedFileDirectory = options.SeedFileDirectory;

            if (string.IsNullOrWhiteSpace(seedFileDirectory))
            {
                throw new InvalidOperationException("Seeding:SeedFileDirectory is not configured.");
            }

            return ResolveSeedFileDirectory(seedFileDirectory);
        }
    }

    public SeedingSource Source => options.Source;

    private static string ResolveSeedFileDirectory(string seedFileDirectory)
    {
        if (Path.IsPathRooted(seedFileDirectory) || Directory.Exists(seedFileDirectory))
        {
            return seedFileDirectory;
        }

        // The development settings refer to the checked-in seed directory from the repository root.
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            var candidate = Path.GetFullPath(seedFileDirectory, directory.FullName);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return seedFileDirectory;
    }
}
