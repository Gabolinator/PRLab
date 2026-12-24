using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutWorkTargetFields
{
    private static readonly WorkTargetType[] AllTypes = Enum.GetValues<WorkTargetType>()
        .Where(type => type != WorkTargetType.Unspecified).ToArray();

    [Parameter] public string Label { get; set; } = "Work target";
    [Parameter] public WorkTarget? Value { get; set; }
    [Parameter] public EventCallback<WorkTarget?> ValueChanged { get; set; }
    [Parameter] public WorkTargetGetDTO? Inherited { get; set; }
    [Parameter] public ICollection<WorkTargetType>? AllowedTypes { get; set; }

    private IEnumerable<WorkTargetType> Types =>
        (AllowedTypes is { Count: > 0 } allowed ? allowed : AllTypes)
            .Append(Value?.TargetType ?? WorkTargetType.Unspecified)
            .Where(type => type != WorkTargetType.Unspecified).Distinct();

    private WorkTarget NewTarget()
    {
        var inherited = Inherited;
        var type = inherited is not null && Types.Contains(inherited.TargetType)
            ? inherited.TargetType
            : Types.FirstOrDefault(WorkTargetType.Repetitions);
        return new WorkTarget
        {
            TargetType = type,
            Value = inherited?.TargetType == type ? inherited.Value : 1,
            Scope = inherited?.TargetType == type ? inherited.Scope : WorkTargetScope.Total
        };
    }
}
