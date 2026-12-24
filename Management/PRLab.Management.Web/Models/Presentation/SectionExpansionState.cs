namespace PRLab.Management.Web.Models.Presentation;

public sealed class SectionExpansionState
{
    private readonly Dictionary<object, bool> sections = new(ReferenceEqualityComparer.Instance);
    private bool? expandAll;

    public bool IsExpanded(object section, bool expandedByDefault) =>
        sections.TryGetValue(section, out var expanded) ? expanded : expandAll ?? expandedByDefault;

    public void SetExpanded(object section, bool expanded) => sections[section] = expanded;

    public void SetAll(bool expanded)
    {
        expandAll = expanded;
        sections.Clear();
    }

    public void Reset()
    {
        expandAll = null;
        sections.Clear();
    }
}
