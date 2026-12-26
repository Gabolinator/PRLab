using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;

namespace PRLab.Management.Web.Common.Import;

public sealed record ImportTarget(EntityType EntityType, EntityPageDefinition Page, string SeedFileName);

public static class ImportTargets
{
    public static IReadOnlyList<ImportTarget> All { get; } =
        [new(EntityType.Equipment, ManagementPages.Equipment, SeedExportFileNames.Equipment),
         new(EntityType.MovementCategory, ManagementPages.MovementCategory, SeedExportFileNames.MovementCategory),
         new(EntityType.Muscle, ManagementPages.Muscle, SeedExportFileNames.Muscle),
         new(EntityType.Movement, ManagementPages.Movement, SeedExportFileNames.Movement),
         new(EntityType.Exercise, ManagementPages.Exercise, SeedExportFileNames.Exercise),
         new(EntityType.Workout, ManagementPages.Workout, SeedExportFileNames.Workout)];

    public static ImportTarget? Find(EntityType? entity) => All.FirstOrDefault(target => target.EntityType == entity);
}
