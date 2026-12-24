using Microsoft.AspNetCore.Components;

namespace PRLab.Management.Web.Components.Forms.Workout;

public partial class WorkoutReferenceSelect
{
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter, EditorRequired] public IEnumerable<(Guid Id, string Name)> Options { get; set; } = [];
    [Parameter] public Guid? Value { get; set; }
    [Parameter] public EventCallback<Guid?> ValueChanged { get; set; }

    private int selectionVersion;
    private ReferenceOption? Selected => Value is { } id
        ? new ReferenceOption(id, Options.FirstOrDefault(option => option.Id == id).Name ?? id.ToString())
        : null;

    private Task<IEnumerable<ReferenceOption>> SearchAsync(string? text, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IEnumerable<ReferenceOption>>(Options
            .Where(option => string.IsNullOrWhiteSpace(text) || option.Name.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(option => option.Name).Select(option => new ReferenceOption(option.Id, option.Name)).ToArray());
    }

    private async Task SelectAsync(ReferenceOption? option)
    {
        await ValueChanged.InvokeAsync(option?.Id);
        if (Value is null && option is not null) selectionVersion++;
        Notify();
    }

    private sealed record ReferenceOption(Guid Id, string Name);
}
