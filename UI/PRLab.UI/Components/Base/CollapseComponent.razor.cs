using System.Globalization;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Helpers;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.Components.Base;

public partial class CollapseComponent
{
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter] public bool Expanded { get; set; }
    [Parameter] public EventCallback<bool> ExpandedChanged { get; set; }
    [Parameter] public CollapseAnimation Animation { get; set; } = new();
    [Parameter] public string? Id { get; set; }

    private string TokenStyle => CssStyleHelper.Build(
        ("--collapse-duration", (Animation.Enabled ? Math.Max(0, Animation.Duration.TotalMilliseconds) : 0)
            .ToString(CultureInfo.InvariantCulture) + "ms"),
        ("--collapse-easing", Animation.Easing));

    public Task SetExpandedAsync(bool expanded) =>
        expanded == Expanded ? Task.CompletedTask : ExpandedChanged.InvokeAsync(expanded);
}
