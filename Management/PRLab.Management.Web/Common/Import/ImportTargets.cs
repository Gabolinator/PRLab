using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Models.Navigation;

namespace PRLab.Management.Web.Common.Import;

public sealed record ImportTarget(EntityType EntityType, EntityPageDefinition Page, string ImportFileName);

public static class ImportTargets
{
    public static IReadOnlyList<ImportTarget> All { get; } =
        [new(EntityType.Equipment, ManagementPages.Equipment, EntityExportFileNames.Equipment),
         new(EntityType.MovementCategory, ManagementPages.MovementCategory, EntityExportFileNames.MovementCategory),
         new(EntityType.Muscle, ManagementPages.Muscle, EntityExportFileNames.Muscle),
         new(EntityType.Movement, ManagementPages.Movement, EntityExportFileNames.Movement),
         new(EntityType.Exercise, ManagementPages.Exercise, EntityExportFileNames.Exercise),
         new(EntityType.Workout, ManagementPages.Workout, EntityExportFileNames.Workout)];

    public static ImportTarget? Find(EntityType? entity) => All.FirstOrDefault(target => target.EntityType == entity);
}
