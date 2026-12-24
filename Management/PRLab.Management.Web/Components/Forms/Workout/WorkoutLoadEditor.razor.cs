using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Models.Forms.Exercise;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutLoadEditor
{
    [Parameter] public string Label { get; set; } = "Load target";
    [Parameter] public LoadTargetGetDTO? Inherited { get; set; }
    [Parameter] public ICollection<LoadTargetType>? AllowedTypes { get; set; }
    [Parameter] public LoadTarget? Value { get; set; }
    [Parameter] public EventCallback<LoadTarget?> ValueChanged { get; set; }

    private static readonly LoadTargetType[] AllTypes = Enum.GetValues<LoadTargetType>();
    private IReadOnlyCollection<LoadTargetType> Types =>
        (AllowedTypes is { Count: > 0 } allowed ? allowed : AllTypes)
            .Append(LoadTargetType.None).Append(Value?.Type ?? LoadTargetType.None).Distinct().ToArray();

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

    private LoadTarget NewLoad()
    {
        if (Inherited is not { } inherited || !Types.Contains(inherited.Type))
        {
            return new LoadTarget { Type = Types.Contains(LoadTargetType.BodyWeight) ? LoadTargetType.BodyWeight : LoadTargetType.None };
        }

        return new LoadTarget
        {
            Type = inherited.Type,
            Value = inherited.Value,
            Unit = inherited.Unit,
            ReferenceRepMax = inherited.ReferenceRepMax,
            LoadReference = inherited.LoadReference is { } reference ? new LoadReference
            {
                Kind = reference.Kind,
                ExerciseId = reference.ExerciseId,
                MovementId = reference.MovementId,
                Name = reference.Name
            } : null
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
