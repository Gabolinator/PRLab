using Microsoft.AspNetCore.Components;
using PRLab.Management.Web.Models.Presentation;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabSectionPanel
{
    private readonly object sectionKey = new();
    private readonly SectionExpansionState localExpansion = new();

    [CascadingParameter] private SectionExpansionState? SectionExpansion { get; set; }
    [Parameter, EditorRequired] public string Text { get; set; } = string.Empty;
    [Parameter] public bool ExpandedByDefault { get; set; }
    [Parameter, EditorRequired] public RenderFragment ChildContent { get; set; } = default!;

    private SectionExpansionState Expansion => SectionExpansion ?? localExpansion;
}
