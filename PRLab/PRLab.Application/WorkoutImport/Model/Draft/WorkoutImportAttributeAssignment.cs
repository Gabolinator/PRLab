using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Application.WorkoutImport.Model.Draft;

using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

public sealed class WorkoutImportAttributeAssignment
{
    public WorkoutImportAttributeType Type { get; init; } = WorkoutImportAttributeType.None;

    public required string Value { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public AssistanceEffect AssistanceEffect { get; init; }
}
