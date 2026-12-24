using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutWorkTargetFields
{
    [Parameter] public WorkTarget? Value { get; set; }
    [Parameter] public EventCallback<WorkTarget?> ValueChanged { get; set; }

    private static readonly WorkTargetType[] Types = Enum.GetValues<WorkTargetType>()
        .Where(type => type != WorkTargetType.Unspecified).ToArray();

    private static WorkTarget NewTarget() => new() { TargetType = WorkTargetType.Repetitions, Value = 1 };
}
