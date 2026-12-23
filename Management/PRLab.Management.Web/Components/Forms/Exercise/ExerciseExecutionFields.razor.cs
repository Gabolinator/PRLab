using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Components.Forms.Exercise;

public partial class ExerciseExecutionFields
{
    [Parameter, EditorRequired] public ExerciseStepFormModel Model { get; set; } = default!;
    [Parameter] public MovementGetDTO? Movement { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback OnChanged { get; set; }

    private (string Name, ExercisePhaseFormModel Model)[] Phases => [("Eccentric", Model.Eccentric), ("Concentric", Model.Concentric)];

    private IEnumerable<MovementExecutionPositionGetDTO> PositionOptions(RepPositionExecutionIntent intent) =>
        (Movement?.ExecutionPositions ?? []).Where(position => intent == RepPositionExecutionIntent.Pause
            ? position.SupportsPause : position.SupportsIsometricHold);

    private Task ChangeIntent(ExercisePositionFormModel position, RepPositionExecutionIntent intent)
    {
        position.Intent = intent;
        if (!PositionOptions(intent).Any(option => option.Id == position.PositionId)) position.PositionId = null;
        return Notify();
    }

    private Task AddPosition()
    {
        var intent = PositionOptions(RepPositionExecutionIntent.Pause).Any()
            ? RepPositionExecutionIntent.Pause : RepPositionExecutionIntent.IsometricHold;
        Model.Positions.Add(new() { Intent = intent });
        return Notify();
    }

    private Task RemovePosition(ExercisePositionFormModel position)
    {
        Model.Positions.Remove(position);
        return Notify();
    }

    private Task Notify() => OnChanged.InvokeAsync();
}
