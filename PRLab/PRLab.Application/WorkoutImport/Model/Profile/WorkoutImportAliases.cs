using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Profile;

public sealed class WorkoutImportAliases
{
    public IReadOnlyDictionary<string, string> EquipmentOn { get; init; } = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> CountedEquipment { get; init; } = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, string> MovementQualityCues { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<string> UnpositionedPauses { get; init; } = [];

    public IReadOnlyList<string> SelfPaced { get; init; } = [];

    public IReadOnlyDictionary<string, string> Equipment { get; init; }
        = new Dictionary<string, string>();

    public IReadOnlyDictionary<string, WorkoutPausePosition> PausePositions { get; init; }
        = new Dictionary<string, WorkoutPausePosition>();

    public IReadOnlyDictionary<string, WorkTargetType> PrescriptionHints { get; init; }
        = new Dictionary<string, WorkTargetType>();

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Exercises { get; init; }
        = new Dictionary<string, IReadOnlyList<string>>();

    public IReadOnlyDictionary<string, WorkoutImportAttributeRule> Attributes { get; init; }
        = new Dictionary<string, WorkoutImportAttributeRule>();
}
