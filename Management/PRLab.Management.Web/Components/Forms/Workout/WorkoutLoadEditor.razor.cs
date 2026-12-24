using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutLoadEditor
{
    [Parameter] public LoadTarget? Value { get; set; }
    [Parameter] public EventCallback<LoadTarget?> ValueChanged { get; set; }

    private static readonly LoadTargetType[] AllTypes = Enum.GetValues<LoadTargetType>();
    private ExerciseLoadFormModel model = new();
    private LoadTarget? source;

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(source, Value)) return;
        source = Value;
        model = new ExerciseLoadFormModel
        {
            Type = Value?.Type ?? LoadTargetType.None, Value = Value?.Value, Unit = Value?.Unit,
            ReferenceRepMax = Value?.ReferenceRepMax, ReferenceKind = Value?.LoadReference?.Kind,
            ReferenceId = Value?.LoadReference?.ExerciseId ?? Value?.LoadReference?.MovementId,
            ReferenceName = Value?.LoadReference?.Name
        };
    }

    private async Task UpdateAsync()
    {
        source = new LoadTarget
        {
            Type = model.Type, Value = model.RequiresValue ? model.Value : null,
            Unit = model.Units.Count > 0 ? model.Unit : null,
            ReferenceRepMax = model.Type == LoadTargetType.PercentageOfOneRepMax ? 1 : model.RequiresRepMax ? model.ReferenceRepMax : null,
            LoadReference = model.AllowsReference && model.ReferenceKind is { } kind ? new LoadReference
            {
                Kind = kind,
                ExerciseId = kind == LoadReferenceKind.Exercise ? model.ReferenceId : null,
                MovementId = kind == LoadReferenceKind.Movement ? model.ReferenceId : null,
                Name = kind == LoadReferenceKind.Named ? StringNormalization.NormalizeOptionalText(model.ReferenceName) : null
            } : null
        };
        await ValueChanged.InvokeAsync(source);
        Notify();
    }
}
