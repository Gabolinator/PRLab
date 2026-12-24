using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutCollection<T> where T : class
{
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter, EditorRequired] public ICollection<T> Items { get; set; } = default!;
    [Parameter, EditorRequired] public Func<T> Create { get; set; } = default!;
    [Parameter, EditorRequired] public RenderFragment<T> ChildContent { get; set; } = default!;
    [Parameter] public bool Reorderable { get; set; } = true;

    private void Add()
    {
        Items.Add(Create());
        Notify();
    }

    private void Remove(T item)
    {
        Items.Remove(item);
        Notify();
    }

    private void Move(int index, int offset)
    {
        var target = index + offset;
        if (target < 0 || target >= Items.Count) return;
        var ordered = Items.ToArray();
        (ordered[index], ordered[target]) = (ordered[target], ordered[index]);
        Items.Clear();
        foreach (var item in ordered) Items.Add(item);
        Notify();
    }
}
