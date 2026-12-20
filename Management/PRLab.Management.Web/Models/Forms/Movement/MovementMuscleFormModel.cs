using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Models.Forms.Movement;

public sealed record MovementMuscleFormModel(Guid MuscleId, string Name, MuscleRole Role);
