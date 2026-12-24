using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutTimeConstraintFields
{
    [Parameter] public TimeConstraint? Value { get; set; }
    [Parameter] public EventCallback<TimeConstraint?> ValueChanged { get; set; }

    private static void ChangeKind(TimeConstraint constraint, TimeConstraintKind kind)
    {
        constraint.Kind = kind;
        constraint.Duration = kind == TimeConstraintKind.RemainingSegmentTime ? null : constraint.Duration ?? TimeSpan.FromMinutes(1);
    }
}
